using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.DTOs.Admin;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/admin/accounts")]
[Authorize(Roles = "Admin")]
public class AdminAccountsController(PharmacyDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<AdminAccountSummaryDto>> GetAccounts(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var roleMap = await (
            from userRole in context.UserRoles.AsNoTracking()
            join identityRole in context.Roles.AsNoTracking() on userRole.RoleId equals identityRole.Id
            select new { userRole.UserId, Role = identityRole.Name! })
            .ToListAsync(cancellationToken);

        var rolesByUser = roleMap
            .GroupBy(x => x.UserId)
            .ToDictionary(x => x.Key, x => x.Select(r => r.Role).FirstOrDefault() ?? "User");

        var users = await context.Users.AsNoTracking()
            .Include(x => x.PharmacyProfile)
            .Include(x => x.OrganizationProfile)
            .Include(x => x.WarehouseProfile)
            .Include(x => x.RepresentativeProfile).ThenInclude(x => x!.WarehouseProfile)
            .Where(x =>
                string.IsNullOrWhiteSpace(search) ||
                x.FullName.Contains(search) ||
                (x.Email != null && x.Email.Contains(search)) ||
                (x.PharmacyProfile != null && x.PharmacyProfile.PharmacyName.Contains(search)) ||
                (x.OrganizationProfile != null && x.OrganizationProfile.OrganizationName.Contains(search)) ||
                (x.WarehouseProfile != null && x.WarehouseProfile.WarehouseName.Contains(search)) ||
                (x.RepresentativeProfile != null && x.RepresentativeProfile.WarehouseProfile.WarehouseName.Contains(search)))
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return users
            .Select(x =>
            {
                var userRole = rolesByUser.GetValueOrDefault(x.Id, "User");
                return new AdminAccountSummaryDto
                {
                    UserId = x.Id,
                    FullName = x.FullName,
                    Email = x.Email ?? string.Empty,
                    PhoneNumber = x.PhoneNumber,
                    Role = userRole,
                    ProfileName = x.PharmacyProfile?.PharmacyName ?? x.OrganizationProfile?.OrganizationName
                        ?? x.WarehouseProfile?.WarehouseName ?? x.RepresentativeProfile?.WarehouseProfile.WarehouseName,
                    City = x.PharmacyProfile?.City ?? x.OrganizationProfile?.City
                        ?? x.WarehouseProfile?.City ?? x.RepresentativeProfile?.WarehouseProfile.City,
                    IsActive = x.IsActive,
                    IsApproved = x.PharmacyProfile?.IsApproved ?? x.OrganizationProfile?.IsApproved
                        ?? x.WarehouseProfile?.IsApproved ?? x.RepresentativeProfile?.WarehouseProfile.IsApproved,
                    CreatedAtUtc = x.CreatedAtUtc
                };
            })
            .Where(x => string.IsNullOrWhiteSpace(role) || x.Role.Equals(role, StringComparison.OrdinalIgnoreCase))
            .Where(x => string.IsNullOrWhiteSpace(status) ||
                        (status == "Active" && x.IsActive) ||
                        (status == "Inactive" && !x.IsActive))
            .ToList();
    }

    [HttpGet("{userId:guid}")]
    public async Task<ActionResult<AdminAccountDetailsDto>> GetAccount(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await context.Users.AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.PharmacyProfile)
            .Include(x => x.OrganizationProfile)
            .Include(x => x.WarehouseProfile)
            .Include(x => x.RepresentativeProfile).ThenInclude(x => x!.WarehouseProfile)
            .Include(x => x.MedicalProfile)
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null) return NotFound();

        var userRole = await (
            from userRoleLink in context.UserRoles.AsNoTracking()
            join identityRole in context.Roles.AsNoTracking() on userRoleLink.RoleId equals identityRole.Id
            where userRoleLink.UserId == userId
            select identityRole.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "User";

        var pharmacy = user.PharmacyProfile;
        var organization = user.OrganizationProfile;
        var medical = user.MedicalProfile;
        var warehouse = user.WarehouseProfile ?? user.RepresentativeProfile?.WarehouseProfile;

        return Ok(new AdminAccountDetailsDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Role = userRole,
            ProfileName = pharmacy?.PharmacyName ?? organization?.OrganizationName ?? warehouse?.WarehouseName,
            City = pharmacy?.City ?? organization?.City ?? warehouse?.City,
            Area = pharmacy?.Area ?? organization?.Area ?? warehouse?.Area,
            Address = pharmacy?.Address ?? organization?.Address ?? warehouse?.Address,
            Description = pharmacy?.Description ?? organization?.Description ?? warehouse?.Description,
            LicenseOrRegistrationNumber = pharmacy?.LicenseNumber ?? organization?.RegistrationNumber ?? warehouse?.LicenseNumber,
            VerificationStatus = organization?.VerificationStatus,
            IsActive = user.IsActive,
            IsApproved = pharmacy?.IsApproved ?? organization?.IsApproved ?? warehouse?.IsApproved,
            CreatedAtUtc = user.CreatedAtUtc,
            Latitude = pharmacy?.Latitude ?? user.CurrentLatitude,
            Longitude = pharmacy?.Longitude ?? user.CurrentLongitude,
            LastLocationUpdatedAtUtc = user.LastLocationUpdatedAtUtc,
            InventoryItemsCount = pharmacy is null ? 0 : await context.InventoryItems.CountAsync(x => x.PharmacyProfileId == pharmacy.Id, cancellationToken),
            MedicineRequestsCount = await context.MedicineRequests.CountAsync(x => x.UserId == userId || (pharmacy != null && x.PharmacyProfileId == pharmacy.Id), cancellationToken),
            CampaignsCount = organization is null ? 0 : await context.DonationCampaigns.CountAsync(x => x.OrganizationProfileId == organization.Id, cancellationToken),
            DonationOffersCount = await context.MedicineDonationOffers.CountAsync(x => x.DonorUserId == userId || (organization != null && x.TargetOrganizationProfileId == organization.Id), cancellationToken),
            AssistanceRequestsCount = await context.MedicineAssistanceRequests.CountAsync(x => x.RequestedByUserId == userId || (organization != null && x.TargetOrganizationProfileId == organization.Id), cancellationToken),
            SearchHistoryCount = await context.SearchHistories.CountAsync(x => x.UserId == userId, cancellationToken),
            NotificationsCount = await context.Notifications.CountAsync(x => x.UserId == userId, cancellationToken),
            BloodType = medical?.BloodType,
            Allergies = medical?.AllergiesSerialized,
            ChronicConditions = medical?.ChronicConditionsSerialized,
            CurrentMedications = medical?.CurrentMedicationsSerialized,
            EmergencyContactName = medical?.EmergencyContactName,
            EmergencyContactPhoneNumber = medical?.EmergencyContactPhoneNumber
        });
    }

    [HttpPut("{userId:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid userId,
        UpdateAdminAccountStatusRequest request,
        CancellationToken cancellationToken)
    {
        var currentUserId = Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var parsed)
            ? parsed
            : Guid.Empty;
        if (userId == currentUserId && !request.IsActive)
            return BadRequest(new { error = "You cannot deactivate your own administrator account." });

        var user = await context.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null) return NotFound();

        if (user.IsActive == request.IsActive)
            return NoContent();

        var reason = string.IsNullOrWhiteSpace(request.Reason)
            ? null
            : request.Reason.Trim();
        if (!request.IsActive && (reason is null || reason.Length < 10))
            return BadRequest(new { error = "A clear suspension reason of at least 10 characters is required." });
        if (reason?.Length > 500)
            return BadRequest(new { error = "The account status reason cannot exceed 500 characters." });

        user.IsActive = request.IsActive;
        await context.Notifications.AddAsync(new Notification
        {
            UserId = user.Id,
            Type = NotificationTypes.AccountStatusUpdated,
            Title = request.IsActive
                ? "تمت إعادة تفعيل حسابك"
                : "تم إيقاف حسابك من إدارة المنصة",
            Message = request.IsActive
                ? $"أعادت إدارة المنصة تفعيل حسابك، ويمكنك استخدام خدمات حسابك مجددًا.{(reason is null ? string.Empty : $" ملاحظة الإدارة: {reason}")}"
                : $"أوقفت إدارة المنصة حسابك. السبب: {reason}. راجع إدارة المنصة إذا كنت تعتقد أن القرار غير صحيح.",
            RelatedEntityId = user.Id,
            RelatedEntityType = nameof(AppUser),
            IsRead = false
        }, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
