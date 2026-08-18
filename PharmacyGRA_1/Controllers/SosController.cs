using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/sos")]
[Authorize]
public sealed class SosController(PharmacyDbContext context) : ControllerBase
{
    private const double RadiusKm = 30;

    [HttpPost]
    [Authorize(Roles = "User")]
    public async Task<ActionResult<object>> Create(CreateUrgentMedicineRequest request, CancellationToken cancellationToken)
    {
        if (!request.ShareContactAndLocation)
            return BadRequest(new { error = "يجب الموافقة على مشاركة بيانات التواصل والموقع مع الصيدليات القريبة." });

        var medicineName = request.MedicineName?.Trim() ?? string.Empty;
        if (medicineName.Length is < 2 or > 200)
            return BadRequest(new { error = "اكتب اسم الدواء المطلوب بشكل واضح." });
        if (request.Message?.Length > 500)
            return BadRequest(new { error = "تفاصيل الحالة يجب ألا تتجاوز 500 حرف." });

        var userId = CurrentUserId();
        var user = await context.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null) return Unauthorized();

        var latitude = request.Latitude ?? user.CurrentLatitude;
        var longitude = request.Longitude ?? user.CurrentLongitude;
        var accuracy = request.AccuracyMeters ?? user.CurrentLocationAccuracyMeters;
        if (latitude is null || longitude is null || latitude is < -90 or > 90 || longitude is < -180 or > 180)
            return BadRequest(new { error = "الموقع الدقيق مطلوب. فعّل إذن الموقع ثم أعد المحاولة." });

        var candidates = await context.PharmacyProfiles.AsNoTracking()
            .Where(x => x.IsApproved && x.IsLocationVerified && x.AppUser.IsActive &&
                        x.Latitude != null && x.Longitude != null)
            .Select(x => new { x.AppUserId, x.Latitude, x.Longitude })
            .ToListAsync(cancellationToken);

        var recipientIds = candidates
            .Where(x => DistanceKm(latitude.Value, longitude.Value, x.Latitude!.Value, x.Longitude!.Value) <= RadiusKm)
            .Select(x => x.AppUserId)
            .Distinct()
            .ToList();

        var alert = new SosAlert
        {
            UserId = userId,
            MedicineName = medicineName,
            Message = request.Message?.Trim() ?? string.Empty,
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

        var adminIds = await (from userRole in context.UserRoles
                              join role in context.Roles on userRole.RoleId equals role.Id
                              where role.Name == "Admin"
                              select userRole.UserId).Distinct().ToListAsync(cancellationToken);
        foreach (var adminId in adminIds)
            context.Notifications.Add(NotificationFor(adminId, alert,
                "طلب مساعدة دوائية عاجلة",
                $"طلب جديد للدواء: {medicineName}. وصل إلى {recipientIds.Count} صيدلية قريبة."));

        await context.SaveChangesAsync(cancellationToken);
        return Ok(new { request = Map(alert, user), recipientCount = recipientIds.Count, radiusKm = RadiusKm });
    }

    [HttpGet("me")]
    [Authorize(Roles = "User")]
    public async Task<IReadOnlyList<object>> Mine(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var items = await context.SosAlerts.AsNoTracking().Include(x => x.User)
            .Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return items.Select(x => Map(x, x.User)).ToList();
    }

    [HttpGet("nearby")]
    [Authorize(Roles = "Pharmacy")]
    public async Task<IReadOnlyList<object>> Nearby([FromQuery] string? status, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var query = context.SosAlerts.AsNoTracking().Include(x => x.User)
            .Where(x => x.Recipients.Any(r => r.RecipientUserId == userId));
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        var items = await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken);
        return items.Select(x => Map(x, x.User)).ToList();
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public async Task<IReadOnlyList<object>> Admin([FromQuery] string? status, CancellationToken cancellationToken)
    {
        var query = context.SosAlerts.AsNoTracking().Include(x => x.User).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        var items = await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken);
        return items.Select(x => Map(x, x.User)).ToList();
    }

    [HttpPut("{id:guid}/status")]
    [Authorize(Roles = "Admin,Pharmacy")]
    public async Task<ActionResult<object>> UpdateStatus(Guid id, UpdateUrgentMedicineStatus request, CancellationToken cancellationToken)
    {
        var next = request.Status?.Trim() ?? string.Empty;
        if (next is not ("InProgress" or "Resolved" or "Cancelled"))
            return BadRequest(new { error = "حالة الطلب غير صالحة." });

        var userId = CurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var alert = await context.SosAlerts.Include(x => x.User).Include(x => x.Recipients)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (alert is null) return NotFound();
        if (!isAdmin && !alert.Recipients.Any(x => x.RecipientUserId == userId)) return Forbid();
        if (!isAdmin && next == "Cancelled") return Forbid();
        if (!isAdmin && alert.HandledByUserId.HasValue && alert.HandledByUserId != userId)
            return Conflict(new { error = "صيدلية أخرى بدأت متابعة هذا الطلب." });

        var handler = await context.Users.AsNoTracking().SingleAsync(x => x.Id == userId, cancellationToken);
        if (next == "InProgress" && !alert.HandledByUserId.HasValue)
        {
            alert.HandledByUserId = userId;
            alert.HandledByName = isAdmin ? "إدارة النظام" : handler.FullName;
        }
        alert.Status = next;
        alert.UpdatedAtUtc = DateTime.UtcNow;
        alert.ResolutionNote = request.Note?.Trim();
        context.Notifications.Add(NotificationFor(alert.UserId, alert,
            "تحديث طلب الدواء العاجل",
            next == "InProgress" ? "بدأت جهة مستلمة متابعة طلبك، يمكنك متابعة الحالة من صفحة الطلبات العاجلة."
            : next == "Resolved" ? "تمت معالجة طلب الدواء العاجل."
            : "تم إلغاء طلب الدواء العاجل."));
        await context.SaveChangesAsync(cancellationToken);
        return Ok(Map(alert, alert.User));
    }

    private Guid CurrentUserId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

    private static Notification NotificationFor(Guid userId, SosAlert alert, string title, string message) => new()
    {
        UserId = userId,
        Type = "UrgentMedicineRequest",
        Title = title,
        Message = message,
        RelatedEntityId = alert.Id,
        RelatedEntityType = "UrgentMedicineRequest"
    };

    private static object Map(SosAlert alert, AppUser user) => new
    {
        alert.Id,
        alert.MedicineName,
        alert.Message,
        alert.Latitude,
        alert.Longitude,
        alert.AccuracyMeters,
        alert.Status,
        alert.CreatedAtUtc,
        alert.UpdatedAtUtc,
        alert.HandledByName,
        alert.ResolutionNote,
        UserName = user.FullName,
        user.PhoneNumber
    };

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

public sealed class CreateUrgentMedicineRequest
{
    public string MedicineName { get; set; } = string.Empty;
    public string? Message { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? AccuracyMeters { get; set; }
    public bool ShareContactAndLocation { get; set; }
}

public sealed class UpdateUrgentMedicineStatus
{
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
}
