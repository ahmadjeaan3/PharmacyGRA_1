using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Admin;
using PharmacyProjectGRA.Application.Abstractions.Notifications;
using PharmacyProjectGRA.Application.DTOs.Admin;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class AdminManagementService(
    PharmacyDbContext context,
    INotificationService notificationService) : IAdminManagementService
{
    public async Task<IReadOnlyList<AdminPharmacyDto>> GetPendingPharmaciesAsync(CancellationToken cancellationToken = default)
    {
        return await context.PharmacyProfiles
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Where(x => !x.IsApproved)
            .OrderBy(x => x.CreatedAtUtc)
            .Select(x => new AdminPharmacyDto
            {
                PharmacyId = x.Id,
                OwnerUserId = x.AppUserId,
                PharmacyName = x.PharmacyName,
                OwnerFullName = x.AppUser.FullName,
                OwnerEmail = x.AppUser.Email ?? string.Empty,
                PhoneNumber = x.AppUser.PhoneNumber,
                LicenseNumber = x.LicenseNumber,
                City = x.City,
                Area = x.Area,
                Address = x.Address,
                IsApproved = x.IsApproved,
                Latitude = x.Latitude,
                Longitude = x.Longitude,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminPharmacyDto> UpdatePharmacyApprovalAsync(
        Guid pharmacyId,
        UpdatePharmacyApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await context.PharmacyProfiles
            .Include(x => x.AppUser)
            .FirstOrDefaultAsync(x => x.Id == pharmacyId, cancellationToken)
            ?? throw new KeyNotFoundException("Pharmacy was not found.");

        var statusChanged = pharmacy.IsApproved != request.IsApproved;
        pharmacy.IsApproved = request.IsApproved;
        await context.SaveChangesAsync(cancellationToken);

        if (statusChanged)
        {
            await notificationService.CreateAsync(
                pharmacy.AppUserId,
                NotificationTypes.PharmacyApprovalUpdated,
                "Pharmacy approval updated",
                request.IsApproved
                    ? $"Your pharmacy {pharmacy.PharmacyName} has been approved."
                    : $"Your pharmacy {pharmacy.PharmacyName} is no longer approved.",
                pharmacy.Id,
                nameof(Domain.Entities.PharmacyProfile),
                cancellationToken);
        }

        return Map(pharmacy);
    }

    public async Task<IReadOnlyList<AdminOrganizationDto>> GetPendingOrganizationsAsync(CancellationToken cancellationToken = default)
    {
        return await context.OrganizationProfiles
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Where(x => !x.IsApproved)
            .OrderBy(x => x.CreatedAtUtc)
            .Select(x => new AdminOrganizationDto
            {
                OrganizationId = x.Id,
                OwnerUserId = x.AppUserId,
                OrganizationName = x.OrganizationName,
                OwnerFullName = x.AppUser.FullName,
                OwnerEmail = x.AppUser.Email ?? string.Empty,
                PhoneNumber = x.AppUser.PhoneNumber,
                RegistrationNumber = x.RegistrationNumber,
                City = x.City,
                Area = x.Area,
                Address = x.Address,
                IsApproved = x.IsApproved,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminOrganizationDto> UpdateOrganizationApprovalAsync(
        Guid organizationId,
        UpdateOrganizationApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        var organization = await context.OrganizationProfiles
            .Include(x => x.AppUser)
            .FirstOrDefaultAsync(x => x.Id == organizationId, cancellationToken)
            ?? throw new KeyNotFoundException("Organization was not found.");

        var statusChanged = organization.IsApproved != request.IsApproved;
        organization.IsApproved = request.IsApproved;
        await context.SaveChangesAsync(cancellationToken);

        if (statusChanged)
        {
            await notificationService.CreateAsync(
                organization.AppUserId,
                NotificationTypes.OrganizationApprovalUpdated,
                "Organization approval updated",
                request.IsApproved
                    ? $"Your organization {organization.OrganizationName} has been approved."
                    : $"Your organization {organization.OrganizationName} is no longer approved.",
                organization.Id,
                nameof(Domain.Entities.OrganizationProfile),
                cancellationToken);
        }

        return Map(organization);
    }

    private static AdminPharmacyDto Map(Domain.Entities.PharmacyProfile pharmacy) =>
        new()
        {
            PharmacyId = pharmacy.Id,
            OwnerUserId = pharmacy.AppUserId,
            PharmacyName = pharmacy.PharmacyName,
            OwnerFullName = pharmacy.AppUser.FullName,
            OwnerEmail = pharmacy.AppUser.Email ?? string.Empty,
            PhoneNumber = pharmacy.AppUser.PhoneNumber,
            LicenseNumber = pharmacy.LicenseNumber,
            City = pharmacy.City,
            Area = pharmacy.Area,
            Address = pharmacy.Address,
            IsApproved = pharmacy.IsApproved,
            Latitude = pharmacy.Latitude,
            Longitude = pharmacy.Longitude,
            CreatedAtUtc = pharmacy.CreatedAtUtc
        };

    private static AdminOrganizationDto Map(Domain.Entities.OrganizationProfile organization) =>
        new()
        {
            OrganizationId = organization.Id,
            OwnerUserId = organization.AppUserId,
            OrganizationName = organization.OrganizationName,
            OwnerFullName = organization.AppUser.FullName,
            OwnerEmail = organization.AppUser.Email ?? string.Empty,
            PhoneNumber = organization.AppUser.PhoneNumber,
            RegistrationNumber = organization.RegistrationNumber,
            City = organization.City,
            Area = organization.Area,
            Address = organization.Address,
            IsApproved = organization.IsApproved,
            CreatedAtUtc = organization.CreatedAtUtc
        };
}
