using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Admin;
using PharmacyProjectGRA.Application.Abstractions.Notifications;
using PharmacyProjectGRA.Application.Abstractions.Organizations;
using PharmacyProjectGRA.Application.DTOs.Admin;
using PharmacyProjectGRA.Application.DTOs.Organizations;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class AdminManagementService(
    PharmacyDbContext context,
    INotificationService notificationService,
    IOrganizationVerificationStorageService verificationStorageService) : IAdminManagementService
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
                nameof(PharmacyProfile),
                cancellationToken);
        }

        return Map(pharmacy);
    }

    public async Task<IReadOnlyList<AdminOrganizationDto>> GetPendingOrganizationsAsync(CancellationToken cancellationToken = default)
    {
        return await context.OrganizationProfiles
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x.VerificationDocuments)
            .Where(x => !x.IsApproved)
            .OrderByDescending(x => x.VerificationSubmittedAtUtc ?? x.CreatedAtUtc)
            .ThenBy(x => x.CreatedAtUtc)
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
                VerificationStatus = x.VerificationStatus,
                VerificationDocumentsCount = x.VerificationDocuments.Count(y => y.IsActive),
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
            .Include(x => x.VerificationDocuments)
            .FirstOrDefaultAsync(x => x.Id == organizationId, cancellationToken)
            ?? throw new KeyNotFoundException("Organization was not found.");

        var statusChanged = organization.IsApproved != request.IsApproved;
        organization.IsApproved = request.IsApproved;

        if (request.IsApproved)
        {
            organization.VerificationStatus = OrganizationVerificationStatuses.Approved;
            organization.VerifiedAtUtc ??= DateTime.UtcNow;
        }
        else if (organization.VerificationStatus == OrganizationVerificationStatuses.Approved)
        {
            organization.VerificationStatus = organization.VerificationDocuments.Any(x => x.IsActive)
                ? OrganizationVerificationStatuses.NeedsUpdate
                : OrganizationVerificationStatuses.PendingDocuments;
            organization.VerifiedAtUtc = null;
        }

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
                nameof(OrganizationProfile),
                cancellationToken);
        }

        return Map(organization);
    }

    public async Task<AdminOrganizationVerificationDto> GetOrganizationVerificationAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        var organization = await context.OrganizationProfiles
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x.VerificationDocuments)
            .FirstOrDefaultAsync(x => x.Id == organizationId, cancellationToken)
            ?? throw new KeyNotFoundException("Organization was not found.");

        return MapVerification(organization);
    }

    public async Task<AdminOrganizationVerificationDto> ReviewOrganizationVerificationAsync(
        Guid organizationId,
        ReviewOrganizationVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var organization = await context.OrganizationProfiles
            .Include(x => x.AppUser)
            .Include(x => x.VerificationDocuments)
            .FirstOrDefaultAsync(x => x.Id == organizationId, cancellationToken)
            ?? throw new KeyNotFoundException("Organization was not found.");

        if (!organization.VerificationDocuments.Any(x => x.IsActive))
        {
            throw new InvalidOperationException("Organization has no verification documents to review.");
        }

        var now = DateTime.UtcNow;
        organization.VerificationStatus = request.VerificationStatus.Trim();
        organization.VerificationNotes = NormalizeOptionalText(request.VerificationNotes);
        organization.IsApproved = organization.VerificationStatus == OrganizationVerificationStatuses.Approved;
        organization.VerifiedAtUtc = organization.IsApproved ? now : null;
        organization.VerificationSubmittedAtUtc ??= now;

        await context.SaveChangesAsync(cancellationToken);

        await notificationService.CreateAsync(
            organization.AppUserId,
            NotificationTypes.OrganizationVerificationReviewed,
            "Organization verification reviewed",
            organization.IsApproved
                ? $"Your organization {organization.OrganizationName} has been verified and approved."
                : $"Your organization {organization.OrganizationName} verification status is now {organization.VerificationStatus}.",
            organization.Id,
            nameof(OrganizationProfile),
            cancellationToken);

        return MapVerification(organization);
    }

    public async Task<OrganizationVerificationDocumentFileDto> GetOrganizationVerificationDocumentAsync(
        Guid organizationId,
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await context.OrganizationVerificationDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.OrganizationProfileId == organizationId && x.Id == documentId && x.IsActive,
                cancellationToken)
            ?? throw new KeyNotFoundException("Verification document was not found.");

        var absolutePath = verificationStorageService.GetAbsolutePath(document.RelativePath);
        if (!File.Exists(absolutePath))
        {
            throw new FileNotFoundException("Verification document file was not found on disk.", absolutePath);
        }

        return new OrganizationVerificationDocumentFileDto
        {
            DocumentId = document.Id,
            OriginalFileName = document.OriginalFileName,
            ContentType = document.ContentType,
            AbsolutePath = absolutePath
        };
    }

    private static AdminPharmacyDto Map(PharmacyProfile pharmacy) =>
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

    private static AdminOrganizationDto Map(OrganizationProfile organization) =>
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
            VerificationStatus = organization.VerificationStatus,
            VerificationDocumentsCount = organization.VerificationDocuments.Count(x => x.IsActive),
            CreatedAtUtc = organization.CreatedAtUtc
        };

    private static AdminOrganizationVerificationDto MapVerification(OrganizationProfile organization) =>
        new()
        {
            OrganizationId = organization.Id,
            OrganizationName = organization.OrganizationName,
            OwnerUserId = organization.AppUserId,
            OwnerFullName = organization.AppUser.FullName,
            OwnerEmail = organization.AppUser.Email ?? string.Empty,
            PhoneNumber = organization.AppUser.PhoneNumber,
            RegistrationNumber = organization.RegistrationNumber,
            IsApproved = organization.IsApproved,
            VerificationStatus = organization.VerificationStatus,
            VerificationNotes = organization.VerificationNotes,
            VerificationSubmittedAtUtc = organization.VerificationSubmittedAtUtc,
            VerifiedAtUtc = organization.VerifiedAtUtc,
            Documents = organization.VerificationDocuments
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new OrganizationVerificationDocumentDto
                {
                    DocumentId = x.Id,
                    DocumentType = x.DocumentType,
                    OriginalFileName = x.OriginalFileName,
                    ContentType = x.ContentType,
                    FileSizeBytes = x.FileSizeBytes,
                    UploadedAtUtc = x.CreatedAtUtc
                })
                .ToList()
        };

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
