using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Notifications;
using PharmacyProjectGRA.Application.Abstractions.Organizations;
using PharmacyProjectGRA.Application.DTOs.Organizations;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class OrganizationManagementService(
    PharmacyDbContext context,
    INotificationService notificationService,
    IOrganizationVerificationStorageService verificationStorageService) : IOrganizationManagementService
{
    private const long MaxVerificationDocumentSizeBytes = 10 * 1024 * 1024;
    private static readonly HashSet<string> AllowedVerificationExtensions =
    [
        ".pdf",
        ".png",
        ".jpg",
        ".jpeg"
    ];

    public async Task<OrganizationDashboardDto> GetMyOrganizationAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: false, cancellationToken);

        var pendingDonationOffersCount = await context.MedicineDonationOffers
            .CountAsync(x =>
                (x.TargetOrganizationProfileId == organization.Id ||
                 (x.DonationCampaignId.HasValue && x.DonationCampaign != null && x.DonationCampaign.OrganizationProfileId == organization.Id)) &&
                x.PharmacyReviewStatus == DonationPharmacyReviewStatuses.Received &&
                x.Status == DonationOfferStatuses.PendingReview,
                cancellationToken);

        var openAssistanceRequestsCount = await context.MedicineAssistanceRequests
            .CountAsync(x =>
                (x.TargetOrganizationProfileId == organization.Id ||
                 (x.DonationCampaignId.HasValue && x.DonationCampaign != null && x.DonationCampaign.OrganizationProfileId == organization.Id)) &&
                (x.Status == MedicineAssistanceRequestStatuses.Open || x.Status == MedicineAssistanceRequestStatuses.UnderReview),
                cancellationToken);

        var recentCampaigns = organization.DonationCampaigns
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(5)
            .Select(x => new DonationCampaignDto
            {
                CampaignId = x.Id,
                OrganizationId = x.OrganizationProfileId,
                OrganizationName = organization.OrganizationName,
                Title = x.Title,
                Description = x.Description,
                RequestedMedicinesSummary = x.RequestedMedicinesSummary,
                City = x.City,
                Area = x.Area,
                IsUrgent = x.IsUrgent,
                AcceptsPublicDonations = x.AcceptsPublicDonations,
                Status = x.Status,
                StartsAtUtc = x.StartsAtUtc,
                EndsAtUtc = x.EndsAtUtc,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToList();

        return MapDashboard(organization, pendingDonationOffersCount, openAssistanceRequestsCount, recentCampaigns);
    }

    public async Task<OrganizationDashboardDto> UpdateMyProfileAsync(
        Guid userId,
        UpdateOrganizationProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: false, cancellationToken);

        organization.OrganizationName = request.OrganizationName.Trim();
        organization.RegistrationNumber = request.RegistrationNumber.Trim();
        organization.City = request.City.Trim();
        organization.Area = request.Area.Trim();
        organization.Address = request.Address.Trim();
        organization.Description = NormalizeOptionalText(request.Description);
        organization.AppUser.PhoneNumber = request.PhoneNumber.Trim();
        organization.AppUser.PhoneNumberConfirmed = !string.IsNullOrWhiteSpace(organization.AppUser.PhoneNumber);

        await context.SaveChangesAsync(cancellationToken);
        return await GetMyOrganizationAsync(userId, cancellationToken);
    }

    public async Task<OrganizationVerificationSummaryDto> GetMyVerificationAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: false, cancellationToken);
        return MapVerificationSummary(organization);
    }

    public async Task<OrganizationVerificationSummaryDto> UploadVerificationDocumentAsync(
        Guid userId,
        string documentType,
        string originalFileName,
        string? contentType,
        long fileSizeBytes,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: false, cancellationToken);
        var normalizedDocumentType = NormalizeDocumentType(documentType);
        var safeOriginalFileName = Path.GetFileName(originalFileName);
        var extension = Path.GetExtension(safeOriginalFileName);

        if (string.IsNullOrWhiteSpace(safeOriginalFileName))
        {
            throw new InvalidOperationException("Document file name is required.");
        }

        if (!AllowedVerificationExtensions.Contains(extension))
        {
            throw new InvalidOperationException("Only PDF, PNG, JPG, and JPEG files are allowed.");
        }

        if (fileSizeBytes <= 0)
        {
            throw new InvalidOperationException("Verification document file is empty.");
        }

        if (fileSizeBytes > MaxVerificationDocumentSizeBytes)
        {
            throw new InvalidOperationException("Verification document size must not exceed 10 MB.");
        }

        var storedDocument = await verificationStorageService.SaveAsync(
            organization.Id,
            safeOriginalFileName,
            contentType,
            content,
            cancellationToken);

        foreach (var existingDocument in organization.VerificationDocuments.Where(x => x.IsActive && x.DocumentType == normalizedDocumentType))
        {
            existingDocument.IsActive = false;
        }

        var document = new OrganizationVerificationDocument
        {
            OrganizationProfileId = organization.Id,
            UploadedByUserId = userId,
            DocumentType = normalizedDocumentType,
            OriginalFileName = safeOriginalFileName,
            StoredFileName = storedDocument.StoredFileName,
            ContentType = storedDocument.ContentType,
            RelativePath = storedDocument.RelativePath,
            FileSizeBytes = fileSizeBytes,
            IsActive = true
        };

        await context.OrganizationVerificationDocuments.AddAsync(document, cancellationToken);

        organization.IsApproved = false;
        organization.VerificationStatus = OrganizationVerificationStatuses.PendingReview;
        organization.VerificationNotes = null;
        organization.VerifiedAtUtc = null;
        organization.VerificationSubmittedAtUtc = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        organization.VerificationDocuments.Add(document);
        return MapVerificationSummary(organization);
    }

    public async Task<OrganizationVerificationDocumentFileDto> GetMyVerificationDocumentAsync(
        Guid userId,
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: false, cancellationToken);

        var document = organization.VerificationDocuments
            .FirstOrDefault(x => x.Id == documentId && x.IsActive)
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
    public async Task<IReadOnlyList<DonationCampaignDto>> GetMyCampaignsAsync(
        Guid userId,
        string? status,
        int take,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: false, cancellationToken);
        var normalizedTake = NormalizeTake(take);

        var query = context.DonationCampaigns
            .AsNoTracking()
            .Include(x => x.OrganizationProfile)
            .Where(x => x.OrganizationProfileId == organization.Id);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x => x.Status == status);
        }

        return await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(normalizedTake)
            .Select(x => new DonationCampaignDto
            {
                CampaignId = x.Id,
                OrganizationId = x.OrganizationProfileId,
                OrganizationName = x.OrganizationProfile.OrganizationName,
                Title = x.Title,
                Description = x.Description,
                RequestedMedicinesSummary = x.RequestedMedicinesSummary,
                City = x.City,
                Area = x.Area,
                IsUrgent = x.IsUrgent,
                AcceptsPublicDonations = x.AcceptsPublicDonations,
                Status = x.Status,
                StartsAtUtc = x.StartsAtUtc,
                EndsAtUtc = x.EndsAtUtc,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<DonationCampaignDto> CreateCampaignAsync(
        Guid userId,
        CreateDonationCampaignRequest request,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: true, cancellationToken);
        var startsAtUtc = request.StartsAtUtc;
        var status = startsAtUtc.HasValue && startsAtUtc.Value > DateTime.UtcNow
            ? DonationCampaignStatuses.Draft
            : DonationCampaignStatuses.Active;

        var campaign = new DonationCampaign
        {
            OrganizationProfileId = organization.Id,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            RequestedMedicinesSummary = NormalizeOptionalText(request.RequestedMedicinesSummary),
            City = NormalizeOptionalText(request.City) ?? organization.City,
            Area = NormalizeOptionalText(request.Area) ?? organization.Area,
            IsUrgent = request.IsUrgent,
            AcceptsPublicDonations = request.AcceptsPublicDonations,
            Status = status,
            StartsAtUtc = startsAtUtc ?? (status == DonationCampaignStatuses.Active ? DateTime.UtcNow : null),
            EndsAtUtc = request.EndsAtUtc
        };

        await context.DonationCampaigns.AddAsync(campaign, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        campaign.OrganizationProfile = organization;
        return MapCampaign(campaign);
    }

    public async Task<DonationCampaignDto> UpdateCampaignAsync(
        Guid userId,
        Guid campaignId,
        UpdateDonationCampaignRequest request,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(
            userId,
            requireApproved: true,
            cancellationToken);

        var campaign = await context.DonationCampaigns
            .Include(x => x.OrganizationProfile)
            .FirstOrDefaultAsync(
                x =>
                    x.Id == campaignId &&
                    x.OrganizationProfileId == organization.Id,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "Donation campaign was not found.");

        var title = request.Title?.Trim();
        var description = request.Description?.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new InvalidOperationException(
                "Campaign title is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new InvalidOperationException(
                "Campaign description is required.");
        }

        if (
            request.StartsAtUtc.HasValue &&
            request.EndsAtUtc.HasValue &&
            request.EndsAtUtc.Value <= request.StartsAtUtc.Value)
        {
            throw new InvalidOperationException(
                "Campaign end date must be after its start date.");
        }

        campaign.Title = title;
        campaign.Description = description;
        campaign.RequestedMedicinesSummary =
            NormalizeOptionalText(
                request.RequestedMedicinesSummary);
        campaign.City =
            NormalizeOptionalText(request.City) ??
            organization.City;
        campaign.Area =
            NormalizeOptionalText(request.Area) ??
            organization.Area;
        campaign.IsUrgent = request.IsUrgent;
        campaign.AcceptsPublicDonations =
            request.AcceptsPublicDonations;
        campaign.StartsAtUtc =
            request.StartsAtUtc;
        campaign.EndsAtUtc =
            request.EndsAtUtc;

        await context.SaveChangesAsync(
            cancellationToken);

        return MapCampaign(campaign);
    }

    public async Task DeleteCampaignAsync(
        Guid userId,
        Guid campaignId,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(
            userId,
            requireApproved: true,
            cancellationToken);

        var campaign = await context.DonationCampaigns
            .FirstOrDefaultAsync(
                x =>
                    x.Id == campaignId &&
                    x.OrganizationProfileId == organization.Id,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "Donation campaign was not found.");

        var hasDonationOffers =
            await context.MedicineDonationOffers
                .AnyAsync(
                    x =>
                        x.DonationCampaignId ==
                        campaign.Id,
                    cancellationToken);

        var hasAssistanceRequests =
            await context.MedicineAssistanceRequests
                .AnyAsync(
                    x =>
                        x.DonationCampaignId ==
                        campaign.Id,
                    cancellationToken);

        if (
            hasDonationOffers ||
            hasAssistanceRequests)
        {
            throw new InvalidOperationException(
                "Campaign cannot be deleted because it has related donation offers or assistance requests. Close or cancel it instead.");
        }

        context.DonationCampaigns.Remove(
            campaign);

        await context.SaveChangesAsync(
            cancellationToken);
    }

    public async Task<DonationCampaignDto> UpdateCampaignStatusAsync(
        Guid userId,
        Guid campaignId,
        UpdateDonationCampaignStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: true, cancellationToken);

        var campaign = await context.DonationCampaigns
            .Include(x => x.OrganizationProfile)
            .FirstOrDefaultAsync(x => x.Id == campaignId && x.OrganizationProfileId == organization.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Donation campaign was not found.");

        campaign.Status = request.Status;

        if (request.Status == DonationCampaignStatuses.Active && !campaign.StartsAtUtc.HasValue)
        {
            campaign.StartsAtUtc = DateTime.UtcNow;
        }

        if (request.Status is DonationCampaignStatuses.Closed or DonationCampaignStatuses.Cancelled)
        {
            campaign.EndsAtUtc ??= DateTime.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
        return MapCampaign(campaign);
    }

    public async Task<IReadOnlyList<OrganizationDonationOfferDto>> GetMyDonationOffersAsync(
        Guid userId,
        OrganizationDonationOfferQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: true, cancellationToken);
        var normalizedTake = NormalizeTake(request.Take);

        var query = context.MedicineDonationOffers
            .AsNoTracking()
            .Include(x => x.DonorUser)
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
            .Include(x => x.ReviewingPharmacyProfile)
            .Include(x => x.DonationCampaign!)
                .ThenInclude(x => x!.OrganizationProfile)
            .Where(x =>
                x.PharmacyReviewStatus == DonationPharmacyReviewStatuses.Received &&
                (x.TargetOrganizationProfileId == organization.Id ||
                 (x.DonationCampaignId.HasValue && x.DonationCampaign != null && x.DonationCampaign.OrganizationProfileId == organization.Id)));

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query = query.Where(x => x.Status == request.Status);
        }

        if (request.CampaignId.HasValue)
        {
            query = query.Where(x => x.DonationCampaignId == request.CampaignId.Value);
        }

        var offers = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(normalizedTake)
            .ToListAsync(cancellationToken);

        return offers.Select(MapOrganizationDonationOffer).ToList();
    }

    public async Task<OrganizationDonationOfferDto> ReviewDonationOfferAsync(
        Guid userId,
        Guid offerId,
        ReviewDonationOfferRequest request,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: true, cancellationToken);

        var offer = await context.MedicineDonationOffers
            .Include(x => x.DonorUser)
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
            .Include(x => x.ReviewingPharmacyProfile)
            .Include(x => x.DonationCampaign!)
                .ThenInclude(x => x!.OrganizationProfile)
            .FirstOrDefaultAsync(x =>
                x.Id == offerId &&
                (x.TargetOrganizationProfileId == organization.Id ||
                 (x.DonationCampaignId.HasValue && x.DonationCampaign != null && x.DonationCampaign.OrganizationProfileId == organization.Id)),
                cancellationToken)
            ?? throw new KeyNotFoundException("Donation offer was not found.");

        if (offer.PharmacyReviewStatus != DonationPharmacyReviewStatuses.Received)
        {
            throw new InvalidOperationException("The donation must be received and verified by the pharmacy before organization review.");
        }

        if (offer.Status is DonationOfferStatuses.Cancelled or DonationOfferStatuses.Rejected or DonationOfferStatuses.Received)
        {
            throw new InvalidOperationException("Donation offer can no longer be reviewed.");
        }

        var now = DateTime.UtcNow;
        offer.Status = request.Status;
        offer.ReviewNote = NormalizeOptionalText(request.ReviewNote);
        offer.ReviewedAtUtc = now;

        if (request.Status == DonationOfferStatuses.Received)
        {
            offer.ReceivedAtUtc = now;
        }

        await context.SaveChangesAsync(cancellationToken);

        await notificationService.CreateAsync(
            offer.DonorUserId,
            NotificationTypes.DonationOfferReviewed,
            "تم تحديث عرض التبرع",
            $"تم تحديث حالة عرض التبرع بدواء {offer.Medicine.Name}.",
            offer.Id,
            nameof(MedicineDonationOffer),
            cancellationToken);

        return MapOrganizationDonationOffer(offer);
    }
    public async Task<IReadOnlyList<OrganizationAssistanceRequestDto>> GetMyAssistanceRequestsAsync(
        Guid userId,
        OrganizationAssistanceRequestQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: true, cancellationToken);
        var normalizedTake = NormalizeTake(request.Take);

        var query = context.MedicineAssistanceRequests
            .AsNoTracking()
            .Include(x => x.RequestedByUser)
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
            .Include(x => x.DonationCampaign!)
                .ThenInclude(x => x!.OrganizationProfile)
            .Where(x =>
                x.TargetOrganizationProfileId == organization.Id ||
                (x.DonationCampaignId.HasValue && x.DonationCampaign != null && x.DonationCampaign.OrganizationProfileId == organization.Id));

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query = query.Where(x => x.Status == request.Status);
        }

        if (request.CampaignId.HasValue)
        {
            query = query.Where(x => x.DonationCampaignId == request.CampaignId.Value);
        }

        var assistanceRequests = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(normalizedTake)
            .ToListAsync(cancellationToken);

        return assistanceRequests.Select(MapOrganizationAssistanceRequest).ToList();
    }

    public async Task<OrganizationAssistanceRequestDto> UpdateAssistanceRequestStatusAsync(
        Guid userId,
        Guid requestId,
        UpdateAssistanceRequestStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var organization = await GetOwnedOrganizationAsync(userId, requireApproved: true, cancellationToken);

        var assistanceRequest = await context.MedicineAssistanceRequests
            .Include(x => x.RequestedByUser)
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
            .Include(x => x.DonationCampaign!)
                .ThenInclude(x => x!.OrganizationProfile)
            .FirstOrDefaultAsync(x =>
                x.Id == requestId &&
                (x.TargetOrganizationProfileId == organization.Id ||
                 (x.DonationCampaignId.HasValue && x.DonationCampaign != null && x.DonationCampaign.OrganizationProfileId == organization.Id)),
                cancellationToken)
            ?? throw new KeyNotFoundException("Assistance request was not found.");

        if (assistanceRequest.Status is MedicineAssistanceRequestStatuses.Cancelled or MedicineAssistanceRequestStatuses.Fulfilled or MedicineAssistanceRequestStatuses.Rejected)
        {
            throw new InvalidOperationException("Assistance request can no longer be updated.");
        }

        var now = DateTime.UtcNow;
        assistanceRequest.Status = request.Status;
        assistanceRequest.ResponseNote = NormalizeOptionalText(request.ResponseNote);
        assistanceRequest.StatusUpdatedAtUtc = now;

        if (request.Status == MedicineAssistanceRequestStatuses.Fulfilled)
        {
            assistanceRequest.FulfilledAtUtc = now;
        }

        await context.SaveChangesAsync(cancellationToken);

        await notificationService.CreateAsync(
            assistanceRequest.RequestedByUserId,
            NotificationTypes.AssistanceRequestUpdated,
            "تم تحديث طلب المساعدة الدوائية",
            $"تم تحديث حالة طلب المساعدة لدواء {assistanceRequest.Medicine.Name}.",
            assistanceRequest.Id,
            nameof(MedicineAssistanceRequest),
            cancellationToken);

        return MapOrganizationAssistanceRequest(assistanceRequest);
    }

    public async Task<IReadOnlyList<OrganizationSummaryDto>> GetApprovedOrganizationsAsync(CancellationToken cancellationToken = default)
    {
        var organizations = await context.OrganizationProfiles
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x.DonationCampaigns)
            .Where(x => x.IsApproved && x.AppUser.IsActive)
            .OrderBy(x => x.OrganizationName)
            .ToListAsync(cancellationToken);

        return organizations.Select(MapOrganizationSummary).ToList();
    }

    public async Task<OrganizationDetailsDto?> GetOrganizationDetailsAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        var organization = await context.OrganizationProfiles
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x.DonationCampaigns)
            .FirstOrDefaultAsync(x => x.Id == organizationId && x.IsApproved && x.AppUser.IsActive, cancellationToken);

        if (organization is null)
        {
            return null;
        }

        var activeCampaigns = organization.DonationCampaigns
            .Where(x => x.Status == DonationCampaignStatuses.Active)
            .OrderByDescending(x => x.IsUrgent)
            .ThenByDescending(x => x.CreatedAtUtc)
            .Select(x => new DonationCampaignDto
            {
                CampaignId = x.Id,
                OrganizationId = x.OrganizationProfileId,
                OrganizationName = organization.OrganizationName,
                Title = x.Title,
                Description = x.Description,
                RequestedMedicinesSummary = x.RequestedMedicinesSummary,
                City = x.City,
                Area = x.Area,
                IsUrgent = x.IsUrgent,
                AcceptsPublicDonations = x.AcceptsPublicDonations,
                Status = x.Status,
                StartsAtUtc = x.StartsAtUtc,
                EndsAtUtc = x.EndsAtUtc,
                CreatedAtUtc = x.CreatedAtUtc
            })
            .ToList();

        return new OrganizationDetailsDto
        {
            OrganizationId = organization.Id,
            OrganizationName = organization.OrganizationName,
            RegistrationNumber = organization.RegistrationNumber,
            City = organization.City,
            Area = organization.Area,
            Address = organization.Address,
            Description = organization.Description,
            PhoneNumber = organization.AppUser.PhoneNumber,
            IsApproved = organization.IsApproved,
            ActiveCampaigns = activeCampaigns
        };
    }

    public async Task<IReadOnlyList<DonationCampaignDto>> GetActiveCampaignsAsync(
        Guid? organizationId,
        int take,
        CancellationToken cancellationToken = default)
    {
        var normalizedTake = NormalizeTake(take);
        var now = DateTime.UtcNow;

        var query = context.DonationCampaigns
            .AsNoTracking()
            .Include(x => x.OrganizationProfile)
                .ThenInclude(x => x.AppUser)
            .Where(x =>
                x.Status == DonationCampaignStatuses.Active &&
                x.OrganizationProfile.IsApproved &&
                x.OrganizationProfile.AppUser.IsActive &&
                (!x.EndsAtUtc.HasValue || x.EndsAtUtc >= now));

        if (organizationId.HasValue)
        {
            query = query.Where(x => x.OrganizationProfileId == organizationId.Value);
        }

        var campaigns = await query
            .OrderByDescending(x => x.IsUrgent)
            .ThenByDescending(x => x.CreatedAtUtc)
            .Take(normalizedTake)
            .ToListAsync(cancellationToken);

        return campaigns.Select(MapCampaign).ToList();
    }

    private async Task<OrganizationProfile> GetOwnedOrganizationAsync(Guid userId, bool requireApproved, CancellationToken cancellationToken)
    {
        var organization = await context.OrganizationProfiles
            .Include(x => x.AppUser)
            .Include(x => x.DonationCampaigns)
            .Include(x => x.VerificationDocuments)
            .FirstOrDefaultAsync(x => x.AppUserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Organization profile was not found.");

        if (!organization.AppUser.IsActive)
        {
            throw new UnauthorizedAccessException("Organization account is inactive.");
        }

        if (requireApproved && !organization.IsApproved)
        {
            throw new InvalidOperationException("Organization account is waiting for admin approval.");
        }

        return organization;
    }
    private static OrganizationDashboardDto MapDashboard(
        OrganizationProfile organization,
        int pendingDonationOffersCount,
        int openAssistanceRequestsCount,
        IReadOnlyList<DonationCampaignDto> recentCampaigns) =>
        new()
        {
            OrganizationId = organization.Id,
            OwnerUserId = organization.AppUserId,
            OwnerFullName = organization.AppUser.FullName,
            OwnerEmail = organization.AppUser.Email ?? string.Empty,
            PhoneNumber = organization.AppUser.PhoneNumber,
            OrganizationName = organization.OrganizationName,
            RegistrationNumber = organization.RegistrationNumber,
            City = organization.City,
            Area = organization.Area,
            Address = organization.Address,
            Description = organization.Description,
            IsApproved = organization.IsApproved,
            VerificationStatus = organization.VerificationStatus,
            VerificationNotes = organization.VerificationNotes,
            VerificationSubmittedAtUtc = organization.VerificationSubmittedAtUtc,
            VerifiedAtUtc = organization.VerifiedAtUtc,
            VerificationDocumentsCount = organization.VerificationDocuments.Count(x => x.IsActive),
            TotalCampaignsCount = organization.DonationCampaigns.Count,
            ActiveCampaignsCount = organization.DonationCampaigns.Count(x => x.Status == DonationCampaignStatuses.Active),
            PendingDonationOffersCount = pendingDonationOffersCount,
            OpenAssistanceRequestsCount = openAssistanceRequestsCount,
            RecentCampaigns = recentCampaigns
        };

    private static OrganizationVerificationSummaryDto MapVerificationSummary(OrganizationProfile organization) =>
        new()
        {
            OrganizationId = organization.Id,
            OrganizationName = organization.OrganizationName,
            IsApproved = organization.IsApproved,
            VerificationStatus = organization.VerificationStatus,
            VerificationNotes = organization.VerificationNotes,
            VerificationSubmittedAtUtc = organization.VerificationSubmittedAtUtc,
            VerifiedAtUtc = organization.VerifiedAtUtc,
            Documents = organization.VerificationDocuments
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(MapDocument)
                .ToList()
        };

    private static OrganizationVerificationDocumentDto MapDocument(OrganizationVerificationDocument document) =>
        new()
        {
            DocumentId = document.Id,
            DocumentType = document.DocumentType,
            OriginalFileName = document.OriginalFileName,
            ContentType = document.ContentType,
            FileSizeBytes = document.FileSizeBytes,
            UploadedAtUtc = document.CreatedAtUtc
        };

    private static OrganizationSummaryDto MapOrganizationSummary(OrganizationProfile organization) =>
        new()
        {
            OrganizationId = organization.Id,
            OrganizationName = organization.OrganizationName,
            RegistrationNumber = organization.RegistrationNumber,
            City = organization.City,
            Area = organization.Area,
            Address = organization.Address,
            Description = organization.Description,
            PhoneNumber = organization.AppUser.PhoneNumber,
            IsApproved = organization.IsApproved,
            ActiveCampaignsCount = organization.DonationCampaigns.Count(x => x.Status == DonationCampaignStatuses.Active),
            CreatedAtUtc = organization.CreatedAtUtc
        };

    private static DonationCampaignDto MapCampaign(DonationCampaign campaign) =>
        new()
        {
            CampaignId = campaign.Id,
            OrganizationId = campaign.OrganizationProfileId,
            OrganizationName = campaign.OrganizationProfile.OrganizationName,
            Title = campaign.Title,
            Description = campaign.Description,
            RequestedMedicinesSummary = campaign.RequestedMedicinesSummary,
            City = campaign.City,
            Area = campaign.Area,
            IsUrgent = campaign.IsUrgent,
            AcceptsPublicDonations = campaign.AcceptsPublicDonations,
            Status = campaign.Status,
            StartsAtUtc = campaign.StartsAtUtc,
            EndsAtUtc = campaign.EndsAtUtc,
            CreatedAtUtc = campaign.CreatedAtUtc
        };

    private static OrganizationDonationOfferDto MapOrganizationDonationOffer(MedicineDonationOffer offer) =>
        new()
        {
            OfferId = offer.Id,
            DonorUserId = offer.DonorUserId,
            DonorFullName = offer.DonorUser.FullName,
            DonorPhoneNumber = offer.DonorUser.PhoneNumber,
            MedicineId = offer.MedicineId,
            MedicineName = offer.Medicine.Name,
            ScientificName = offer.Medicine.ScientificName,
            TargetOrganizationId = offer.TargetOrganizationProfileId ?? offer.DonationCampaign?.OrganizationProfileId,
            TargetOrganizationName = offer.TargetOrganizationProfile?.OrganizationName ?? offer.DonationCampaign?.OrganizationProfile.OrganizationName,
            CampaignId = offer.DonationCampaignId,
            CampaignTitle = offer.DonationCampaign?.Title,
            ReviewingPharmacyId = offer.ReviewingPharmacyProfileId,
            ReviewingPharmacyName = offer.ReviewingPharmacyProfile?.PharmacyName ?? string.Empty,
            DonationImageUrl = $"/api/donation-images/{offer.Id}",
            PharmacyReviewStatus = offer.PharmacyReviewStatus,
            PharmacyReviewNote = offer.PharmacyReviewNote,
            PharmacyReceivedAtUtc = offer.PharmacyReceivedAtUtc,
            PackageCount = offer.PackageCount,
            ExpiryDateUtc = offer.ExpiryDateUtc,
            IsSealed = offer.IsSealed,
            Status = offer.Status,
            Notes = offer.Notes,
            ReviewNote = offer.ReviewNote,
            CreatedAtUtc = offer.CreatedAtUtc,
            ReviewedAtUtc = offer.ReviewedAtUtc,
            ReceivedAtUtc = offer.ReceivedAtUtc
        };

    private static OrganizationAssistanceRequestDto MapOrganizationAssistanceRequest(MedicineAssistanceRequest assistanceRequest) =>
        new()
        {
            RequestId = assistanceRequest.Id,
            RequestedByUserId = assistanceRequest.RequestedByUserId,
            RequesterFullName = assistanceRequest.RequestedByUser.FullName,
            RequesterPhoneNumber = assistanceRequest.RequestedByUser.PhoneNumber,
            MedicineId = assistanceRequest.MedicineId,
            MedicineName = assistanceRequest.Medicine.Name,
            ScientificName = assistanceRequest.Medicine.ScientificName,
            TargetOrganizationId = assistanceRequest.TargetOrganizationProfileId ?? assistanceRequest.DonationCampaign?.OrganizationProfileId,
            TargetOrganizationName = assistanceRequest.TargetOrganizationProfile?.OrganizationName ?? assistanceRequest.DonationCampaign?.OrganizationProfile.OrganizationName,
            CampaignId = assistanceRequest.DonationCampaignId,
            CampaignTitle = assistanceRequest.DonationCampaign?.Title,
            RequestedPackageCount = assistanceRequest.RequestedPackageCount,
            NeededBeforeUtc = assistanceRequest.NeededBeforeUtc,
            Status = assistanceRequest.Status,
            Notes = assistanceRequest.Notes,
            ResponseNote = assistanceRequest.ResponseNote,
            CreatedAtUtc = assistanceRequest.CreatedAtUtc,
            StatusUpdatedAtUtc = assistanceRequest.StatusUpdatedAtUtc,
            FulfilledAtUtc = assistanceRequest.FulfilledAtUtc
        };

    private static int NormalizeTake(int take) => take < 1 ? 20 : Math.Min(take, 100);

    private static string NormalizeDocumentType(string documentType)
    {
        var normalizedDocumentType = documentType.Trim();
        if (!OrganizationDocumentTypes.All.Contains(normalizedDocumentType))
        {
            throw new InvalidOperationException("Verification document type is not supported.");
        }

        return normalizedDocumentType;
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
