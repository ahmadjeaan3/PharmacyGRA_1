using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Admin;
using PharmacyProjectGRA.Application.DTOs.Admin;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class AdminManagementService(PharmacyDbContext context) : IAdminManagementService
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

        pharmacy.IsApproved = request.IsApproved;
        await context.SaveChangesAsync(cancellationToken);

        return Map(pharmacy);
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
}
