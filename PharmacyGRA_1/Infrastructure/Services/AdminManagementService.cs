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
            .Include(x => x.LicenseVerifications)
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
                LicenseVerificationStatus = x.LicenseVerifications
                    .Where(y => y.IsActive)
                    .OrderByDescending(y => y.CreatedAtUtc)
                    .Select(y => y.Status)
                    .FirstOrDefault(),
                LicenseVerificationMatchScore = x.LicenseVerifications
                    .Where(y => y.IsActive)
                    .OrderByDescending(y => y.CreatedAtUtc)
                    .Select(y => y.MatchScore)
                    .FirstOrDefault(),
                IsLicenseNameMatch = x.LicenseVerifications
                    .Where(y => y.IsActive)
                    .OrderByDescending(y => y.CreatedAtUtc)
                    .Select(y => y.IsNameMatch)
                    .FirstOrDefault(),
                LicenseVerificationSubmittedAtUtc = x.LicenseVerifications
                    .Where(y => y.IsActive)
                    .OrderByDescending(y => y.CreatedAtUtc)
                    .Select(y => (DateTime?)y.CreatedAtUtc)
                    .FirstOrDefault(),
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
            .Include(x => x.LicenseVerifications)
            .FirstOrDefaultAsync(x => x.Id == pharmacyId, cancellationToken)
            ?? throw new KeyNotFoundException("Pharmacy was not found.");

        var statusChanged = pharmacy.IsApproved != request.IsApproved;
        pharmacy.IsApproved = request.IsApproved;
        var activeVerification = pharmacy.LicenseVerifications
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefault();

        if (activeVerification is null)
        {
            throw new InvalidOperationException("A license document must be submitted before making an approval decision.");
        }

        var reason = request.Reason?.Trim();
        if (request.IsManualDecision)
        {
            if (string.IsNullOrWhiteSpace(reason) || reason.Length < 10)
            {
                throw new InvalidOperationException("A manual review note of at least 10 characters is required.");
            }

            activeVerification.Status = request.IsApproved
                ? PharmacyLicenseVerificationStatuses.ManuallyApproved
                : PharmacyLicenseVerificationStatuses.ManuallyRejected;
            activeVerification.ManualReviewNote = reason;
            activeVerification.ManuallyReviewedAtUtc = DateTime.UtcNow;
            activeVerification.ProcessedAtUtc = DateTime.UtcNow;
            if (!request.IsApproved)
            {
                activeVerification.RejectionReason = reason;
            }
        }
        else if (request.IsApproved && activeVerification.Status != PharmacyLicenseVerificationStatuses.Matched)
        {
            throw new InvalidOperationException("Automatic approval requires a successful license match. Use a documented manual decision when review is required.");
        }
        else if (!request.IsApproved && !string.IsNullOrWhiteSpace(reason))
        {
            activeVerification.Status = PharmacyLicenseVerificationStatuses.Rejected;
            activeVerification.RejectionReason = reason;
            activeVerification.ProcessedAtUtc = DateTime.UtcNow;
        }
        await context.SaveChangesAsync(cancellationToken);

        if (statusChanged || (!request.IsApproved && !string.IsNullOrWhiteSpace(reason)))
        {
            await notificationService.CreateAsync(
                pharmacy.AppUserId,
                NotificationTypes.PharmacyApprovalUpdated,
                "تحديث اعتماد الصيدلية",
                request.IsApproved
                    ? $"تم اعتماد صيدلية {pharmacy.PharmacyName}."
                    : $"تم رفض اعتماد صيدلية {pharmacy.PharmacyName}.{(string.IsNullOrWhiteSpace(reason) ? string.Empty : $" السبب: {reason}")}",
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
            .Where(x => !x.IsApproved && x.VerificationStatus != WarehouseVerificationStatuses.Rejected)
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

    public async Task<IReadOnlyList<AdminWarehouseDto>> GetPendingWarehousesAsync(CancellationToken cancellationToken = default) =>
        await context.WarehouseProfiles.AsNoTracking()
            .Include(x => x.AppUser)
            .Where(x => !x.IsApproved)
            .OrderBy(x => x.CreatedAtUtc)
            .Select(x => new AdminWarehouseDto
            {
                WarehouseId = x.Id,
                OwnerUserId = x.AppUserId,
                WarehouseName = x.WarehouseName,
                OwnerFullName = x.AppUser.FullName,
                OwnerEmail = x.AppUser.Email ?? string.Empty,
                PhoneNumber = x.AppUser.PhoneNumber,
                LicenseNumber = x.LicenseNumber,
                City = x.City,
                Area = x.Area,
                Address = x.Address,
                IsApproved = x.IsApproved,
                VerificationStatus = x.VerificationStatus,
                ManualReviewNote = x.ManualReviewNote,
                ManuallyReviewedAtUtc = x.ManuallyReviewedAtUtc,
                IsAccountActive = x.AppUser.IsActive,
                MinimumOrderAmount = x.MinimumOrderAmount,
                DeliveryFee = x.DeliveryFee,
                MedicineBatchesCount = x.MedicineBatches.Count,
                RepresentativesCount = x.Representatives.Count,
                CreatedAtUtc = x.CreatedAtUtc
            }).ToListAsync(cancellationToken);

    public async Task<AdminWarehouseDto> UpdateWarehouseApprovalAsync(
        Guid warehouseId, UpdateWarehouseApprovalRequest request, CancellationToken cancellationToken = default)
    {
        var warehouse = await context.WarehouseProfiles.Include(x => x.AppUser)
            .Include(x => x.MedicineBatches).Include(x => x.Representatives)
            .SingleOrDefaultAsync(x => x.Id == warehouseId, cancellationToken)
            ?? throw new KeyNotFoundException("Warehouse was not found.");
        if (!warehouse.AppUser.IsActive && request.IsApproved)
            throw new InvalidOperationException("A suspended account cannot be approved.");
        var reason = request.Reason?.Trim();
        if (!request.IsManualDecision)
            throw new InvalidOperationException("Warehouse approval decisions must be recorded as manual decisions.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Length < 10)
            throw new InvalidOperationException("A manual review note of at least 10 characters is required.");
        warehouse.IsApproved = request.IsApproved;
        warehouse.VerificationStatus = request.IsApproved
            ? WarehouseVerificationStatuses.Approved
            : WarehouseVerificationStatuses.Rejected;
        warehouse.ManualReviewNote = reason;
        warehouse.ManuallyReviewedAtUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        await notificationService.CreateAsync(warehouse.AppUserId, "WarehouseApprovalUpdated",
            "تحديث اعتماد المستودع",
            request.IsApproved ? $"تم اعتماد مستودع {warehouse.WarehouseName} يدويًا بعد مراجعة الإدارة."
                : $"تم رفض اعتماد مستودع {warehouse.WarehouseName}. السبب: {reason}",
            warehouse.Id, nameof(WarehouseProfile), cancellationToken);
        return Map(warehouse);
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
                "تحديث اعتماد المنظمة",
                request.IsApproved
                    ? $"تم اعتماد منظمة {organization.OrganizationName}."
                    : $"تم إلغاء اعتماد منظمة {organization.OrganizationName}.",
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
            "تمت مراجعة ملف المنظمة",
            organization.IsApproved
                ? $"تم التحقق من منظمة {organization.OrganizationName} واعتمادها."
                : $"تم تحديث حالة التحقق لمنظمة {organization.OrganizationName}.",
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
            LicenseVerificationStatus = pharmacy.LicenseVerifications
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => x.Status)
                .FirstOrDefault(),
            LicenseVerificationMatchScore = pharmacy.LicenseVerifications
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => x.MatchScore)
                .FirstOrDefault(),
            IsLicenseNameMatch = pharmacy.LicenseVerifications
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => x.IsNameMatch)
                .FirstOrDefault(),
            LicenseVerificationSubmittedAtUtc = pharmacy.LicenseVerifications
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => (DateTime?)x.CreatedAtUtc)
                .FirstOrDefault(),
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

    private static AdminWarehouseDto Map(WarehouseProfile x) => new()
    {
        WarehouseId = x.Id, OwnerUserId = x.AppUserId, WarehouseName = x.WarehouseName,
        OwnerFullName = x.AppUser.FullName, OwnerEmail = x.AppUser.Email ?? string.Empty,
        PhoneNumber = x.AppUser.PhoneNumber, LicenseNumber = x.LicenseNumber,
        City = x.City, Area = x.Area, Address = x.Address, IsApproved = x.IsApproved,
        VerificationStatus = x.VerificationStatus, ManualReviewNote = x.ManualReviewNote,
        ManuallyReviewedAtUtc = x.ManuallyReviewedAtUtc,
        IsAccountActive = x.AppUser.IsActive, MinimumOrderAmount = x.MinimumOrderAmount,
        DeliveryFee = x.DeliveryFee, MedicineBatchesCount = x.MedicineBatches.Count,
        RepresentativesCount = x.Representatives.Count, CreatedAtUtc = x.CreatedAtUtc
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
