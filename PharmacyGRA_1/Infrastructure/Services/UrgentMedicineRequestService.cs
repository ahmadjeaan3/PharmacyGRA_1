using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Sos;
using PharmacyProjectGRA.Application.Common;
using PharmacyProjectGRA.Application.DTOs.Sos;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public sealed class UrgentMedicineRequestService(PharmacyDbContext context) : IUrgentMedicineRequestService
{
    private const double RadiusKm = 30;

    public async Task<UrgentMedicineCreateResultDto> CreateForUserAsync(
        Guid userId,
        CreateUrgentMedicineRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!request.ShareContactAndLocation)
            throw new ArgumentException("يجب الموافقة على مشاركة بيانات التواصل والموقع مع الصيدليات القريبة.");

        var medicineName = ValidateMedicineName(request.MedicineName);
        var message = ValidateMessage(request.Message);
        var user = await context.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new UnauthorizedAccessException("تعذر تحديد حساب المستخدم.");

        var latitude = request.Latitude ?? user.CurrentLatitude;
        var longitude = request.Longitude ?? user.CurrentLongitude;
        var accuracy = request.AccuracyMeters ?? user.CurrentLocationAccuracyMeters;
        if (!ValidCoordinates(latitude, longitude, requirePair: true))
            throw new ArgumentException("الموقع الدقيق مطلوب. فعّل إذن الموقع ثم أعد المحاولة.");

        var candidates = await context.PharmacyProfiles.AsNoTracking()
            .Where(x => x.IsApproved && x.IsLocationVerified && x.AppUser.IsActive &&
                        x.Latitude != null && x.Longitude != null)
            .Select(x => new { x.AppUserId, x.Latitude, x.Longitude })
            .ToListAsync(cancellationToken);

        var recipientIds = candidates
            .Where(x => DistanceKm(latitude!.Value, longitude!.Value, x.Latitude!.Value, x.Longitude!.Value) <= RadiusKm)
            .Select(x => x.AppUserId)
            .Distinct()
            .ToList();

        var alert = new SosAlert
        {
            UserId = userId,
            MedicineName = medicineName,
            Message = message,
            Latitude = latitude,
            Longitude = longitude,
            AccuracyMeters = accuracy,
            Recipients = recipientIds.Select(id => new SosAlertRecipient { RecipientUserId = id }).ToList()
        };
        context.SosAlerts.Add(alert);

        foreach (var recipientId in recipientIds)
            context.Notifications.Add(NotificationFor(recipientId, alert,
                "طلب دواء عاجل قريب",
                $"مستخدم قريب بحاجة إلى: {medicineName}. افتح الطلب للتواصل ورؤية الموقع."));

        await NotifyAdminsAsync(alert,
            "طلب مساعدة دوائية عاجلة",
            $"طلب جديد للدواء: {medicineName}. وصل إلى {recipientIds.Count} صيدلية قريبة.",
            cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
        return new UrgentMedicineCreateResultDto
        {
            Request = Map(alert, user),
            RecipientCount = recipientIds.Count,
            RadiusKm = RadiusKm
        };
    }

    public async Task<GuestUrgentMedicineCreateResultDto> CreateGuestAsync(
        CreateGuestUrgentMedicineRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(request.Website))
            throw new ArgumentException("تعذر إرسال الطلب.");
        if (!request.ShareContactAndLocation)
            throw new ArgumentException("يجب الموافقة على مشاركة بيانات التواصل مع الصيدليات المعتمدة.");

        var fullName = request.FullName?.Trim() ?? string.Empty;
        var phoneNumber = NormalizePhone(request.PhoneNumber);
        var medicineName = ValidateMedicineName(request.MedicineName);
        var area = request.Area?.Trim() ?? string.Empty;
        var message = ValidateMessage(request.Message);
        if (fullName.Length is < 2 or > 120)
            throw new ArgumentException("اكتب الاسم بشكل واضح.");
        if (phoneNumber.Length is < 7 or > 20)
            throw new ArgumentException("اكتب رقم هاتف صحيحاً للتواصل معك.");
        if (area.Length is < 2 or > 200)
            throw new ArgumentException("اكتب المنطقة أو الحي لتسهيل الوصول إليك.");
        if (!ValidCoordinates(request.Latitude, request.Longitude, requirePair: false))
            throw new ArgumentException("إحداثيات الموقع غير صالحة.");

        var duplicateSince = DateTime.UtcNow.AddMinutes(-5);
        var duplicateExists = await context.SosAlerts.AsNoTracking().AnyAsync(x =>
            x.UserId == null && x.GuestPhoneNumber == phoneNumber && x.MedicineName == medicineName &&
            x.CreatedAtUtc >= duplicateSince && x.Status == UrgentMedicineRequestStatuses.New,
            cancellationToken);
        if (duplicateExists)
            throw new ConflictException("تم استلام طلب مماثل لهذا الرقم مؤخراً. استخدم رمز المتابعة بدلاً من إعادة الإرسال.");

        var candidates = await context.PharmacyProfiles.AsNoTracking()
            .Where(x => x.IsApproved && x.AppUser.IsActive)
            .Select(x => new { x.AppUserId, x.IsLocationVerified, x.Latitude, x.Longitude, x.City, x.Area })
            .ToListAsync(cancellationToken);

        var recipientIds = request.Latitude.HasValue
            ? candidates.Where(x => x.IsLocationVerified && x.Latitude.HasValue && x.Longitude.HasValue &&
                    DistanceKm(request.Latitude.Value, request.Longitude!.Value, x.Latitude.Value, x.Longitude.Value) <= RadiusKm)
                .Select(x => x.AppUserId).Distinct().ToList()
            : candidates.Where(x => AreaMatches(area, x.City, x.Area))
                .Select(x => x.AppUserId).Distinct().Take(50).ToList();

        if (recipientIds.Count == 0)
            recipientIds = candidates.Where(x => AreaMatches(area, x.City, x.Area))
                .Select(x => x.AppUserId).Distinct().Take(50).ToList();

        var accessToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var alert = new SosAlert
        {
            GuestFullName = fullName,
            GuestPhoneNumber = phoneNumber,
            GuestArea = area,
            PublicReferenceCode = CreateReferenceCode(),
            PublicAccessTokenHash = HashToken(accessToken),
            MedicineName = medicineName,
            Message = message,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            AccuracyMeters = request.AccuracyMeters,
            Recipients = recipientIds.Select(id => new SosAlertRecipient { RecipientUserId = id }).ToList()
        };
        context.SosAlerts.Add(alert);

        foreach (var recipientId in recipientIds)
            context.Notifications.Add(NotificationFor(recipientId, alert,
                "طلب دواء عاجل من زائر",
                $"زائر في {area} بحاجة إلى: {medicineName}. افتح الطلب للتواصل والمتابعة."));

        await NotifyAdminsAsync(alert,
            "طلب دواء عاجل من دون حساب",
            $"طلب جديد للدواء: {medicineName} في {area}. وصل إلى {recipientIds.Count} صيدلية.",
            cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
        return new GuestUrgentMedicineCreateResultDto
        {
            ReferenceCode = alert.PublicReferenceCode,
            TrackingToken = accessToken,
            Status = alert.Status,
            RecipientCount = recipientIds.Count,
            RadiusKm = request.Latitude.HasValue ? RadiusKm : null
        };
    }

    public async Task<GuestUrgentMedicineTrackingDto> TrackGuestAsync(
        string trackingToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(trackingToken) || trackingToken.Length is < 32 or > 128)
            throw new KeyNotFoundException("رمز المتابعة غير صحيح أو لم يعد متاحاً.");

        var tokenHash = HashToken(trackingToken.Trim());
        var alert = await context.SosAlerts.AsNoTracking()
            .SingleOrDefaultAsync(x => x.PublicAccessTokenHash == tokenHash, cancellationToken)
            ?? throw new KeyNotFoundException("رمز المتابعة غير صحيح أو لم يعد متاحاً.");

        return new GuestUrgentMedicineTrackingDto
        {
            PublicReferenceCode = alert.PublicReferenceCode,
            MedicineName = alert.MedicineName,
            GuestArea = alert.GuestArea,
            Status = alert.Status,
            CreatedAtUtc = alert.CreatedAtUtc,
            UpdatedAtUtc = alert.UpdatedAtUtc,
            HandledByName = alert.HandledByName,
            ResolutionNote = alert.ResolutionNote
        };
    }

    public async Task<IReadOnlyList<UrgentMedicineRequestDto>> GetMineAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var items = await context.SosAlerts.AsNoTracking().Include(x => x.User)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return items.Select(x => Map(x, x.User)).ToList();
    }

    public async Task<IReadOnlyList<UrgentMedicineRequestDto>> GetNearbyAsync(
        Guid pharmacyUserId,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await context.PharmacyProfiles.AsNoTracking()
            .Where(x => x.AppUserId == pharmacyUserId && x.IsApproved && x.AppUser.IsActive)
            .Select(x => new { x.City, x.Area })
            .SingleOrDefaultAsync(cancellationToken);
        if (pharmacy is null) return [];

        var city = pharmacy.City.Trim();
        var area = pharmacy.Area.Trim();
        var query = context.SosAlerts.AsNoTracking().Include(x => x.User)
            .Where(x => x.Recipients.Any(r => r.RecipientUserId == pharmacyUserId) ||
                        (x.Status == UrgentMedicineRequestStatuses.New && !x.Recipients.Any() && x.GuestArea != null &&
                         ((!string.IsNullOrEmpty(city) && x.GuestArea.Contains(city)) ||
                          (!string.IsNullOrEmpty(area) && x.GuestArea.Contains(area)))));
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.Status == status.Trim());

        var items = await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken);
        return items.Select(x => Map(x, x.User)).ToList();
    }

    public async Task<IReadOnlyList<UrgentMedicineRequestDto>> GetAdminAsync(
        string? status,
        CancellationToken cancellationToken = default)
    {
        var query = context.SosAlerts.AsNoTracking().Include(x => x.User).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.Status == status.Trim());
        var items = await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken);
        return items.Select(x => Map(x, x.User)).ToList();
    }

    public async Task<UrgentMedicineRequestDto> UpdateStatusAsync(
        Guid actorUserId,
        bool isAdmin,
        Guid requestId,
        UpdateUrgentMedicineStatus request,
        CancellationToken cancellationToken = default)
    {
        var next = request.Status?.Trim() ?? string.Empty;
        if (next is not (UrgentMedicineRequestStatuses.InProgress or
                         UrgentMedicineRequestStatuses.Resolved or
                         UrgentMedicineRequestStatuses.Cancelled))
            throw new ArgumentException("حالة الطلب غير صالحة.");
        if (request.Note?.Length > 500)
            throw new ArgumentException("ملاحظة المعالجة يجب ألا تتجاوز 500 حرف.");

        var alert = await context.SosAlerts.Include(x => x.User).Include(x => x.Recipients)
            .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken)
            ?? throw new KeyNotFoundException("طلب الدواء العاجل غير موجود.");
        var isRecipient = alert.Recipients.Any(x => x.RecipientUserId == actorUserId);
        if (!isAdmin && !isRecipient)
        {
            var pharmacy = await context.PharmacyProfiles.AsNoTracking()
                .Where(x => x.AppUserId == actorUserId && x.IsApproved && x.AppUser.IsActive)
                .Select(x => new { x.City, x.Area })
                .SingleOrDefaultAsync(cancellationToken);
            var canClaimLocalUnassigned = next == UrgentMedicineRequestStatuses.InProgress &&
                alert.Status == UrgentMedicineRequestStatuses.New && !alert.Recipients.Any() &&
                pharmacy is not null && AreaMatches(alert.GuestArea, pharmacy.City, pharmacy.Area);
            if (!canClaimLocalUnassigned)
                throw new ForbiddenAccessException("هذا الطلب غير موجّه إلى صيدليتك.");
            alert.Recipients.Add(new SosAlertRecipient { RecipientUserId = actorUserId });
        }

        if (!isAdmin && next == UrgentMedicineRequestStatuses.Cancelled)
            throw new ForbiddenAccessException("إلغاء الطلب متاح للإدارة فقط.");
        if (!isAdmin && alert.HandledByUserId.HasValue && alert.HandledByUserId != actorUserId)
            throw new ConflictException("صيدلية أخرى بدأت متابعة هذا الطلب.");

        var handler = await context.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == actorUserId, cancellationToken)
            ?? throw new UnauthorizedAccessException("تعذر تحديد حساب منفذ الإجراء.");
        if (next == UrgentMedicineRequestStatuses.InProgress && !alert.HandledByUserId.HasValue)
        {
            alert.HandledByUserId = actorUserId;
            alert.HandledByName = isAdmin ? "إدارة النظام" : handler.FullName;
        }

        alert.Status = next;
        alert.UpdatedAtUtc = DateTime.UtcNow;
        alert.ResolutionNote = request.Note?.Trim();
        if (alert.UserId.HasValue)
            context.Notifications.Add(NotificationFor(alert.UserId.Value, alert,
                "تحديث طلب الدواء العاجل",
                next == UrgentMedicineRequestStatuses.InProgress
                    ? "بدأت جهة مستلمة متابعة طلبك، يمكنك متابعة الحالة من صفحة الطلبات العاجلة."
                    : next == UrgentMedicineRequestStatuses.Resolved
                        ? "تمت معالجة طلب الدواء العاجل."
                        : "تم إلغاء طلب الدواء العاجل."));

        await context.SaveChangesAsync(cancellationToken);
        return Map(alert, alert.User);
    }

    private async Task NotifyAdminsAsync(
        SosAlert alert,
        string title,
        string message,
        CancellationToken cancellationToken)
    {
        var adminIds = await (from userRole in context.UserRoles
                              join role in context.Roles on userRole.RoleId equals role.Id
                              where role.Name == "Admin"
                              select userRole.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
        foreach (var adminId in adminIds)
            context.Notifications.Add(NotificationFor(adminId, alert, title, message));
    }

    private static string ValidateMedicineName(string? value)
    {
        var medicineName = value?.Trim() ?? string.Empty;
        if (medicineName.Length is < 2 or > 200)
            throw new ArgumentException("اكتب اسم الدواء المطلوب بشكل واضح.");
        return medicineName;
    }

    private static string ValidateMessage(string? value)
    {
        var message = value?.Trim() ?? string.Empty;
        if (message.Length > 500)
            throw new ArgumentException("تفاصيل الحالة يجب ألا تتجاوز 500 حرف.");
        return message;
    }

    private static bool ValidCoordinates(double? latitude, double? longitude, bool requirePair)
    {
        if (requirePair && (!latitude.HasValue || !longitude.HasValue)) return false;
        if (latitude.HasValue != longitude.HasValue) return false;
        return (!latitude.HasValue || latitude is >= -90 and <= 90) &&
               (!longitude.HasValue || longitude is >= -180 and <= 180);
    }

    private static Notification NotificationFor(Guid userId, SosAlert alert, string title, string message) => new()
    {
        UserId = userId,
        Type = "UrgentMedicineRequest",
        Title = title,
        Message = message,
        RelatedEntityId = alert.Id,
        RelatedEntityType = "UrgentMedicineRequest"
    };

    private static UrgentMedicineRequestDto Map(SosAlert alert, AppUser? user) => new()
    {
        Id = alert.Id,
        MedicineName = alert.MedicineName,
        Message = alert.Message,
        Latitude = alert.Latitude,
        Longitude = alert.Longitude,
        AccuracyMeters = alert.AccuracyMeters,
        Status = alert.Status,
        CreatedAtUtc = alert.CreatedAtUtc,
        UpdatedAtUtc = alert.UpdatedAtUtc,
        HandledByName = alert.HandledByName,
        ResolutionNote = alert.ResolutionNote,
        UserName = user?.FullName ?? alert.GuestFullName ?? "زائر",
        PhoneNumber = user?.PhoneNumber ?? alert.GuestPhoneNumber,
        Area = alert.GuestArea,
        IsGuest = alert.UserId is null,
        PublicReferenceCode = alert.PublicReferenceCode
    };

    private static string NormalizePhone(string? phone) =>
        new((phone ?? string.Empty).Where(ch => char.IsDigit(ch) || ch == '+').ToArray());

    private static string CreateReferenceCode() =>
        $"URG-{DateTime.UtcNow:yyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}";

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    private static bool AreaMatches(string? requestedArea, string? pharmacyCity, string? pharmacyArea)
    {
        var requested = NormalizeArea(requestedArea);
        var city = NormalizeArea(pharmacyCity);
        var area = NormalizeArea(pharmacyArea);
        if (requested.Length < 2) return false;
        return city.Length >= 2 && requested.Contains(city, StringComparison.Ordinal) ||
               area.Length >= 2 && requested.Contains(area, StringComparison.Ordinal);
    }

    private static string NormalizeArea(string? value) =>
        string.Concat((value ?? string.Empty).Trim().ToLowerInvariant()
            .Where(ch => char.IsLetterOrDigit(ch) || char.IsWhiteSpace(ch)))
            .Replace(" ", string.Empty, StringComparison.Ordinal);

    private static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusKm = 6371;
        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return earthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;
}
