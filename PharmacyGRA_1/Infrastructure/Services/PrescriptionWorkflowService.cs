using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Prescriptions;
using PharmacyProjectGRA.Application.DTOs.Prescriptions;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Domain.Services;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class PrescriptionWorkflowService(
    PharmacyDbContext context,
    IPrescriptionExtractionClient extractionClient) : IPrescriptionWorkflowService
{
    private const int MaxFileBytes = 10 * 1024 * 1024;
    private static readonly string[] AllowedTypes = ["image/jpeg", "image/png", "application/pdf"];

    public async Task<PrescriptionOrderDto> AnalyzeAsync(
        Guid userId, Stream file, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        if (!AllowedTypes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("يُسمح فقط بملف PDF أو صورة PNG/JPEG واضحة ومطبوعة.");

        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length is 0 or > MaxFileBytes)
            throw new InvalidOperationException("حجم ملف الوصفة يجب أن يكون بين 1 بايت و10 ميغابايت.");

        var content = buffer.ToArray();
        var extraction = await extractionClient.ExtractAsync(content, fileName, contentType, cancellationToken)
            ?? throw new InvalidOperationException("خدمة قراءة الوصفة غير متاحة حاليًا. شغّل المساعد الذكي ثم أعد المحاولة.");
        if (!extraction.IsPrintedAndReadable || extraction.Medicines.Count == 0)
            throw new InvalidOperationException(extraction.RejectionReason ?? "الوصفة غير واضحة أو مكتوبة بخط اليد. ارفع وصفة مطبوعة وواضحة.");

        var medicines = await context.Medicines.AsNoTracking().ToListAsync(cancellationToken);
        var todayUtc = DateTime.UtcNow.Date;
        var stockedMedicineIds = await context.InventoryItems.AsNoTracking()
            .Where(x =>
                x.IsAvailable &&
                x.Quantity > 0 &&
                (!x.ExpiryDateUtc.HasValue || x.ExpiryDateUtc.Value >= todayUtc))
            .Select(x => x.MedicineId)
            .Distinct()
            .ToHashSetAsync(cancellationToken);
        var profile = await context.UserMedicalProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        var allergies = Deserialize(profile?.AllergiesSerialized);
        var currentMedications = Deserialize(profile?.CurrentMedicationsSerialized);
        var warnings = new List<string>();

        var order = new PrescriptionOrder
        {
            UserId = userId,
            OriginalFileName = Path.GetFileName(fileName),
            ContentType = contentType,
            FileHash = Convert.ToHexString(SHA256.HashData(content)),
            UpdatedAtUtc = DateTime.UtcNow
        };

        foreach (var extracted in extraction.Medicines)
        {
            var matched = BestMedicineMatch(extracted.Name, medicines, stockedMedicineIds);
            order.Items.Add(new PrescriptionOrderItem
            {
                MedicineId = matched?.Id,
                ExtractedName = extracted.Name.Trim(),
                Strength = extracted.Strength,
                DosageInstructions = extracted.DosageInstructions,
                RequestedQuantity = Math.Clamp(extracted.Quantity, 1, 100),
                ExtractionConfidence = extracted.Confidence
            });

            if (matched is null)
            {
                warnings.Add($"لم نطابق «{extracted.Name}» مع دليل أدوية المنصة؛ راجعه يدويًا.");
                continue;
            }

            var searchable = $"{matched.Name} {matched.ScientificName} {matched.Composition}".ToLowerInvariant();
            foreach (var allergy in allergies.Where(x => !string.IsNullOrWhiteSpace(x)))
                if (searchable.Contains(allergy.ToLowerInvariant()))
                    warnings.Add($"تحذير حساسية محتمل: {allergy} يتطابق مع {matched.Name}. لا تستخدم الدواء قبل مراجعة الصيدلي.");

            foreach (var current in currentMedications.Where(x => !string.IsNullOrWhiteSpace(x)))
                if (searchable.Contains(current.ToLowerInvariant()) || current.Contains(matched.Name, StringComparison.OrdinalIgnoreCase))
                    warnings.Add($"تنبيه: {matched.Name} موجود أو مشابه لأحد أدويتك الحالية ({current}). تحقق من عدم تكرار الجرعة.");
        }

        order.WarningsSerialized = JsonSerializer.Serialize(warnings.Distinct().ToList());
        await context.PrescriptionOrders.AddAsync(order, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return await MapAsync(order, includeMatches: true, cancellationToken);
    }

    public async Task<IReadOnlyList<PrescriptionOrderDto>> GetMineAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await ExpireReservationsAsync(cancellationToken);
        var orders = await Query().Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAtUtc).Take(50).ToListAsync(cancellationToken);
        return orders.Select(MapBasic).ToList();
    }

    public async Task<PrescriptionOrderDto> GetMineByIdAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default)
    {
        await ExpireReservationsAsync(cancellationToken);
        var order = await Query().FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Prescription order was not found.");
        return await MapAsync(order, order.Status == PrescriptionOrderStatuses.Analyzed, cancellationToken);
    }

    public async Task<PrescriptionOrderDto> ReserveAsync(Guid userId, Guid orderId, ReservePrescriptionRequest request, CancellationToken cancellationToken = default)
    {
        PrescriptionOrder? reservedOrder = null;
        var strategy = context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            context.ChangeTracker.Clear();
            await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            await ExpireReservationsAsync(cancellationToken);
            var order = await Query(tracking: true).FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId, cancellationToken)
                ?? throw new KeyNotFoundException("Prescription order was not found.");
            if (order.Status != PrescriptionOrderStatuses.Analyzed)
                throw new InvalidOperationException("لا يمكن حجز هذه الوصفة في حالتها الحالية.");

            var pharmacy = await context.PharmacyProfiles.Include(x => x.AppUser)
                .FirstOrDefaultAsync(x => x.Id == request.PharmacyId && x.IsApproved, cancellationToken)
                ?? throw new KeyNotFoundException("Pharmacy was not found.");
            var inventory = await context.InventoryItems
                .Include(x => x.Medicine)
                .Where(x =>
                    x.PharmacyProfileId == pharmacy.Id &&
                    x.IsAvailable &&
                    (!x.ExpiryDateUtc.HasValue || x.ExpiryDateUtc.Value >= DateTime.UtcNow.Date))
                .ToListAsync(cancellationToken);

            var reservedItems = 0;
            foreach (var item in order.Items)
            {
                var stock = inventory
                    .Where(x => x.Quantity > 0 && MedicineMatchesItem(item, x.Medicine))
                    .OrderByDescending(x => x.MedicineId == item.MedicineId)
                    .FirstOrDefault();
                var quantity = stock is null ? 0 : Math.Min(stock.Quantity, item.RequestedQuantity);
                if (quantity <= 0) continue;
                item.MedicineId = stock!.MedicineId;
                stock!.Quantity -= quantity;
                stock.IsAvailable = stock.Quantity > 0;
                item.ReservedQuantity = quantity;
                reservedItems++;
            }
            if (reservedItems == 0)
                throw new InvalidOperationException("لا يتوفر أي دواء من الوصفة في هذه الصيدلية حاليًا.");

            order.PharmacyProfileId = pharmacy.Id;
            order.Status = PrescriptionOrderStatuses.Reserved;
            order.ReservedUntilUtc = DateTime.UtcNow.AddMinutes(20);
            order.MatchPercentage = Math.Round(100m * reservedItems / Math.Max(1, order.Items.Count), 2);
            order.PickupCode = RandomNumberGenerator.GetInt32(10000000, 99999999).ToString();
            order.UpdatedAtUtc = DateTime.UtcNow;
            await AddNotificationAsync(userId, "PrescriptionReserved", "تم حجز الوصفة", $"تم حجز {reservedItems} من {order.Items.Count} أدوية لمدة 20 دقيقة لدى {pharmacy.PharmacyName}.", order.Id);
            await AddNotificationAsync(pharmacy.AppUserId, "PrescriptionReserved", "حجز وصفة جديد", "وصل حجز وصفة جديد ويجب تجهيزه قبل انتهاء المهلة.", order.Id);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            reservedOrder = order;
        });
        return MapBasic(reservedOrder
            ?? throw new InvalidOperationException("Prescription reservation did not complete."));
    }

    public async Task<PrescriptionOrderDto> CancelAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await Query(tracking: true).FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Prescription order was not found.");
        if (order.Status is PrescriptionOrderStatuses.Collected or PrescriptionOrderStatuses.Cancelled or PrescriptionOrderStatuses.Expired)
            throw new InvalidOperationException("لا يمكن إلغاء الوصفة في حالتها الحالية.");
        await RestoreInventoryAsync(order, cancellationToken);
        order.Status = PrescriptionOrderStatuses.Cancelled;
        order.UpdatedAtUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        return MapBasic(order);
    }

    public async Task<PrescriptionOrderDto> ActivateRemindersAsync(Guid userId, Guid orderId, ActivatePrescriptionRemindersRequest request, CancellationToken cancellationToken = default)
    {
        var order = await Query(tracking: true).FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Prescription order was not found.");
        if (order.Status != PrescriptionOrderStatuses.Collected)
            throw new InvalidOperationException("يمكن تفعيل التذكيرات بعد استلام الوصفة فقط.");
        order.DoseRemindersEnabled = request.DoseRemindersEnabled;
        order.RefillReminderEnabled = request.RefillReminderEnabled;
        context.MedicationReminders.RemoveRange(order.Reminders);
        foreach (var item in order.Items)
        {
            order.Reminders.Add(new MedicationReminder
            {
                UserId = userId,
                MedicineId = item.MedicineId,
                MedicineName = item.Medicine?.Name ?? item.ExtractedName,
                DosageInstructions = item.DosageInstructions,
                ReminderTime = request.ReminderTime,
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
                EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(Math.Clamp(request.DurationDays, 1, 365))),
                RefillDueAtUtc = request.RefillReminderEnabled ? DateTime.UtcNow.AddDays(Math.Clamp(request.RefillAfterDays, 1, 365)) : null
            });
        }
        await context.SaveChangesAsync(cancellationToken);
        return MapBasic(order);
    }

    public async Task<IReadOnlyList<PrescriptionOrderDto>> GetForPharmacyAsync(Guid pharmacyUserId, CancellationToken cancellationToken = default)
    {
        await ExpireReservationsAsync(cancellationToken);
        var pharmacyId = await GetPharmacyIdAsync(pharmacyUserId, cancellationToken);
        var orders = await Query().Where(x => x.PharmacyProfileId == pharmacyId).OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(cancellationToken);
        return orders.Select(MapBasic).ToList();
    }

    public async Task<PrescriptionOrderDto> UpdateStatusAsync(Guid pharmacyUserId, Guid orderId, UpdatePrescriptionStatusRequest request, CancellationToken cancellationToken = default)
    {
        var pharmacyId = await GetPharmacyIdAsync(pharmacyUserId, cancellationToken);
        var order = await Query(tracking: true).FirstOrDefaultAsync(x => x.Id == orderId && x.PharmacyProfileId == pharmacyId, cancellationToken)
            ?? throw new KeyNotFoundException("Prescription order was not found.");
        if (order.ReservedUntilUtc <= DateTime.UtcNow && order.Status == PrescriptionOrderStatuses.Reserved)
        {
            await RestoreInventoryAsync(order, cancellationToken);
            order.Status = PrescriptionOrderStatuses.Expired;
            await context.SaveChangesAsync(cancellationToken);
            throw new InvalidOperationException("انتهت مهلة الحجز.");
        }
        if (request.Status == PrescriptionOrderStatuses.ReadyForPickup && order.Status == PrescriptionOrderStatuses.Reserved)
            order.Status = PrescriptionOrderStatuses.ReadyForPickup;
        else if (request.Status == PrescriptionOrderStatuses.Collected &&
                 order.Status == PrescriptionOrderStatuses.ReadyForPickup &&
                 string.Equals(order.PickupCode, request.PickupCode, StringComparison.Ordinal))
        {
            order.Status = PrescriptionOrderStatuses.Collected;
            order.CollectedAtUtc = DateTime.UtcNow;
        }
        else throw new InvalidOperationException("انتقال الحالة أو رمز الاستلام غير صالح.");
        order.UpdatedAtUtc = DateTime.UtcNow;
        await AddNotificationAsync(order.UserId, "PrescriptionStatusUpdated", "تحديث حالة الوصفة",
            order.Status == PrescriptionOrderStatuses.Collected ? "تم تأكيد استلام الوصفة. يمكنك تفعيل تذكيرات الجرعات وإعادة التعبئة." : "أصبحت وصفتك جاهزة للاستلام.", order.Id);
        await context.SaveChangesAsync(cancellationToken);
        return MapBasic(order);
    }

    private IQueryable<PrescriptionOrder> Query(bool tracking = false)
    {
        var query = context.PrescriptionOrders.Include(x => x.PharmacyProfile).Include(x => x.Items).ThenInclude(x => x.Medicine).Include(x => x.Reminders).AsQueryable();
        return tracking ? query : query.AsNoTracking();
    }

    private async Task<PrescriptionOrderDto> MapAsync(PrescriptionOrder order, bool includeMatches, CancellationToken cancellationToken)
    {
        var dto = MapBasic(order);
        if (!includeMatches) return dto;
        dto.PharmacyMatches = await BuildMatchesAsync(order, cancellationToken);
        return dto;
    }

    private PrescriptionOrderDto MapBasic(PrescriptionOrder order) => new()
    {
        Id = order.Id, Status = order.Status, OriginalFileName = order.OriginalFileName,
        PharmacyId = order.PharmacyProfileId, PharmacyName = order.PharmacyProfile?.PharmacyName,
        MatchPercentage = order.MatchPercentage, ReservedUntilUtc = order.ReservedUntilUtc,
        QrPayload = order.PickupCode is null ? null : $"pharmacy://prescriptions/{order.Id}/pickup?code={order.PickupCode}",
        Warnings = Deserialize(order.WarningsSerialized),
        Items = order.Items.Select(x => new PrescriptionItemDto
        {
            Id = x.Id, MedicineId = x.MedicineId, ExtractedName = x.ExtractedName,
            MatchedMedicineName = x.Medicine?.Name, ScientificName = x.Medicine?.ScientificName,
            Strength = x.Strength, DosageInstructions = x.DosageInstructions,
            RequestedQuantity = x.RequestedQuantity, ReservedQuantity = x.ReservedQuantity,
            ExtractionConfidence = x.ExtractionConfidence
        }).ToList(),
        DoseRemindersEnabled = order.DoseRemindersEnabled, RefillReminderEnabled = order.RefillReminderEnabled,
        CreatedAtUtc = order.CreatedAtUtc
    };

    private async Task<IReadOnlyList<PrescriptionPharmacyMatchDto>> BuildMatchesAsync(PrescriptionOrder order, CancellationToken cancellationToken)
    {
        var user = await context.Users.AsNoTracking().FirstAsync(x => x.Id == order.UserId, cancellationToken);
        var pharmacies = await context.PharmacyProfiles.AsNoTracking().Where(x => x.IsApproved)
            .Include(x => x.InventoryItems).ThenInclude(x => x.Medicine)
            .ToListAsync(cancellationToken);
        return pharmacies.Select(p =>
        {
            var available = order.Items.Count(item => p.InventoryItems.Any(inventory =>
                inventory.IsAvailable &&
                inventory.Quantity > 0 &&
                !InventoryAvailabilityRules.IsExpired(inventory.ExpiryDateUtc, DateTime.UtcNow) &&
                MedicineMatchesItem(item, inventory.Medicine)));
            var total = order.Items.Count;
            return new PrescriptionPharmacyMatchDto
            {
                PharmacyId = p.Id, PharmacyName = p.PharmacyName, Address = p.Address,
                AvailableItems = available, TotalItems = total,
                MatchPercentage = Math.Round(100m * available / Math.Max(1, total), 2),
                HasCompletePrescription = available == total,
                DistanceMeters = Distance(user.CurrentLatitude, user.CurrentLongitude, p.Latitude, p.Longitude)
            };
        }).Where(x => x.AvailableItems > 0)
          .OrderByDescending(x => x.HasCompletePrescription).ThenByDescending(x => x.MatchPercentage).ThenBy(x => x.DistanceMeters ?? double.MaxValue)
          .Take(20).ToList();
    }

    private async Task ExpireReservationsAsync(CancellationToken cancellationToken)
    {
        var expired = await Query(tracking: true).Where(x => x.Status == PrescriptionOrderStatuses.Reserved && x.ReservedUntilUtc <= DateTime.UtcNow).ToListAsync(cancellationToken);
        foreach (var order in expired)
        {
            await RestoreInventoryAsync(order, cancellationToken);
            order.Status = PrescriptionOrderStatuses.Expired;
            order.UpdatedAtUtc = DateTime.UtcNow;
            await AddNotificationAsync(order.UserId, "PrescriptionExpired", "انتهت مهلة حجز الوصفة", "تم تحرير الكميات المحجوزة بعد انتهاء مهلة 20 دقيقة.", order.Id);
        }
        if (expired.Count > 0) await context.SaveChangesAsync(cancellationToken);
    }

    private async Task RestoreInventoryAsync(PrescriptionOrder order, CancellationToken cancellationToken)
    {
        if (!order.PharmacyProfileId.HasValue) return;
        var ids = order.Items.Where(x => x.MedicineId.HasValue && x.ReservedQuantity > 0).Select(x => x.MedicineId!.Value).ToList();
        var stock = await context.InventoryItems.Where(x => x.PharmacyProfileId == order.PharmacyProfileId && ids.Contains(x.MedicineId)).ToListAsync(cancellationToken);
        foreach (var item in order.Items.Where(x => x.MedicineId.HasValue && x.ReservedQuantity > 0))
        {
            var inventory = stock.FirstOrDefault(x => x.MedicineId == item.MedicineId);
            if (inventory is not null) { inventory.Quantity += item.ReservedQuantity; inventory.IsAvailable = true; }
            item.ReservedQuantity = 0;
        }
    }

    private async Task<Guid> GetPharmacyIdAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.PharmacyProfiles.Where(x => x.AppUserId == userId).Select(x => x.Id).FirstOrDefaultAsync(cancellationToken) is var id && id != Guid.Empty
            ? id : throw new UnauthorizedAccessException("Pharmacy profile was not found.");

    private Task AddNotificationAsync(Guid userId, string type, string title, string message, Guid orderId) =>
        context.Notifications.AddAsync(new Notification { UserId = userId, Type = type, Title = title, Message = message, RelatedEntityId = orderId, RelatedEntityType = "PrescriptionOrder" }).AsTask();

    private static Medicine? BestMedicineMatch(
        string value,
        IReadOnlyList<Medicine> medicines,
        IReadOnlySet<Guid> stockedMedicineIds)
    {
        var normalized = value.Trim();
        return medicines
            .Where(x => x.Name.Equals(normalized, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => stockedMedicineIds.Contains(x.Id))
            .FirstOrDefault()
            ?? medicines
                .Where(x => NamesMatch(normalized, x.Name))
                .OrderByDescending(x => stockedMedicineIds.Contains(x.Id))
                .ThenBy(x => Math.Abs(x.Name.Length - normalized.Length))
                .FirstOrDefault();
    }

    private static bool MedicineMatchesItem(PrescriptionOrderItem item, Medicine medicine) =>
        item.MedicineId == medicine.Id ||
        NamesMatch(item.ExtractedName, medicine.Name) ||
        (item.Medicine is not null && NamesMatch(item.Medicine.Name, medicine.Name));

    private static bool NamesMatch(string left, string right)
    {
        var first = NormalizeMedicineName(left);
        var second = NormalizeMedicineName(right);
        if (first.Length == 0 || second.Length == 0) return false;
        if (first.Equals(second, StringComparison.OrdinalIgnoreCase)) return true;
        return Math.Min(first.Length, second.Length) >= 4 &&
               (first.Contains(second, StringComparison.OrdinalIgnoreCase) ||
                second.Contains(first, StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeMedicineName(string value) =>
        new(value.Trim().Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    private static List<string> Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? []; }
        catch { return json.Split(['،', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(); }
    }

    private static double? Distance(double? lat1, double? lon1, double? lat2, double? lon2)
    {
        if (!lat1.HasValue || !lon1.HasValue || !lat2.HasValue || !lon2.HasValue) return null;
        const double radius = 6371000;
        var dLat = (lat2.Value - lat1.Value) * Math.PI / 180;
        var dLon = (lon2.Value - lon1.Value) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(lat1.Value * Math.PI / 180) * Math.Cos(lat2.Value * Math.PI / 180) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return radius * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
