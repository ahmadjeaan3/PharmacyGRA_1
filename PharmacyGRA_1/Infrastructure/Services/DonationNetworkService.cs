using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Donations;
using PharmacyProjectGRA.Application.Abstractions.Notifications;
using PharmacyProjectGRA.Application.DTOs.Donations;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class DonationNetworkService(
    PharmacyDbContext context,
    INotificationService notificationService) : IDonationNetworkService
{
    public async Task<IReadOnlyList<DonationVerificationPharmacyDto>> GetVerificationPharmaciesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("User account is inactive.");
        }

        var pharmacies = await context.PharmacyProfiles
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Where(x => x.IsApproved && x.AppUser.IsActive)
            .Select(x => new
            {
                x.Id,
                x.PharmacyName,
                x.City,
                x.Area,
                x.Address,
                x.Latitude,
                x.Longitude
            })
            .ToListAsync(cancellationToken);

        return pharmacies
            .Select(pharmacy => new DonationVerificationPharmacyDto
            {
                PharmacyId = pharmacy.Id,
                PharmacyName = pharmacy.PharmacyName,
                City = pharmacy.City,
                Area = pharmacy.Area,
                Address = pharmacy.Address,
                DistanceMeters =
                    user.CurrentLatitude.HasValue &&
                    user.CurrentLongitude.HasValue &&
                    pharmacy.Latitude.HasValue &&
                    pharmacy.Longitude.HasValue
                        ? DistanceHelper.CalculateDistanceMeters(
                            user.CurrentLatitude.Value,
                            user.CurrentLongitude.Value,
                            pharmacy.Latitude.Value,
                            pharmacy.Longitude.Value)
                        : null
            })
            .OrderBy(x => x.DistanceMeters.HasValue ? 0 : 1)
            .ThenBy(x => x.DistanceMeters)
            .ThenBy(x => x.PharmacyName)
            .Take(100)
            .ToList();
    }

    public async Task<DonationOfferDto> CreateDonationOfferAsync(
        Guid userId,
        CreateMedicineDonationOfferRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureActiveUserAsync(userId, cancellationToken);
        await EnsureMedicineExistsAsync(request.MedicineId, cancellationToken);
        var (organization, campaign) = await ResolveTargetAsync(request.TargetOrganizationId, request.CampaignId, requireDonationEnabled: true, cancellationToken);
        var pharmacy = await context.PharmacyProfiles
            .Include(x => x.AppUser)
            .FirstOrDefaultAsync(x => x.Id == request.ReviewingPharmacyId, cancellationToken)
            ?? throw new KeyNotFoundException("Reviewing pharmacy was not found.");

        if (!pharmacy.IsApproved || !pharmacy.AppUser.IsActive)
        {
            throw new InvalidOperationException("Selected reviewing pharmacy is not available.");
        }

        var offer = new MedicineDonationOffer
        {
            DonorUserId = userId,
            MedicineId = request.MedicineId,
            TargetOrganizationProfileId = organization.Id,
            DonationCampaignId = campaign?.Id,
            ReviewingPharmacyProfileId = pharmacy.Id,
            PackageCount = request.PackageCount,
            ExpiryDateUtc = request.ExpiryDateUtc,
            IsSealed = request.IsSealed,
            DonationImage = new MedicineDonationOfferImage
            {
                Data = request.ImageData,
                ContentType = request.ImageContentType,
                FileName = request.ImageFileName
            },
            Notes = NormalizeOptionalText(request.Notes),
            Status = DonationOfferStatuses.PendingReview,
            PharmacyReviewStatus = DonationPharmacyReviewStatuses.Pending
        };

        await context.MedicineDonationOffers.AddAsync(offer, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        var medicineName = await context.Medicines
            .Where(x => x.Id == request.MedicineId)
            .Select(x => x.Name)
            .FirstAsync(cancellationToken);

        await notificationService.CreateAsync(
            pharmacy.AppUserId,
            NotificationTypes.DonationOfferCreated,
            "عرض تبرع يحتاج تحقق الصيدلية",
            $"يوجد عرض تبرع بدواء {medicineName} بانتظار فحص العبوة والصلاحية قبل تحويله إلى {organization.OrganizationName}.",
            offer.Id,
            nameof(MedicineDonationOffer),
            cancellationToken);

        return await GetOfferAsync(offer.Id, userId, cancellationToken);
    }

    public async Task<IReadOnlyList<DonationOfferDto>> GetMyDonationOffersAsync(
        Guid userId,
        DonationOfferQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureActiveUserAsync(userId, cancellationToken);
        var normalizedTake = NormalizeTake(request.Take);

        var query = context.MedicineDonationOffers
            .AsNoTracking()
            .Include(x => x.DonorUser)
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
            .Include(x => x.ReviewingPharmacyProfile)
            .Include(x => x.DonationCampaign!)
                .ThenInclude(x => x!.OrganizationProfile)
            .Where(x => x.DonorUserId == userId);

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query = query.Where(x => x.Status == request.Status);
        }

        var offers = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(normalizedTake)
            .ToListAsync(cancellationToken);

        return offers.Select(MapDonationOffer).ToList();
    }

    public async Task<IReadOnlyList<DonationOfferDto>> GetPharmacyDonationOffersAsync(
        Guid pharmacyUserId,
        DonationOfferQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetOwnedPharmacyAsync(pharmacyUserId, cancellationToken);
        var normalizedTake = NormalizeTake(request.Take);

        var query = context.MedicineDonationOffers
            .AsNoTracking()
            .Include(x => x.DonorUser)
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
            .Include(x => x.ReviewingPharmacyProfile)
            .Include(x => x.DonationCampaign!)
                .ThenInclude(x => x!.OrganizationProfile)
            .Where(x => x.ReviewingPharmacyProfileId == pharmacy.Id);

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query = query.Where(x => x.PharmacyReviewStatus == request.Status || x.Status == request.Status);
        }

        var offers = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(normalizedTake)
            .ToListAsync(cancellationToken);

        return offers.Select(MapDonationOffer).ToList();
    }

    public async Task<DonationOfferDto> ReviewDonationOfferByPharmacyAsync(
        Guid pharmacyUserId,
        Guid offerId,
        PharmacyDonationReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetOwnedPharmacyAsync(pharmacyUserId, cancellationToken);
        var offer = await context.MedicineDonationOffers
            .Include(x => x.DonorUser)
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
                .ThenInclude(x => x!.AppUser)
            .Include(x => x.ReviewingPharmacyProfile)
            .Include(x => x.DonationCampaign!)
                .ThenInclude(x => x!.OrganizationProfile)
                    .ThenInclude(x => x.AppUser)
            .FirstOrDefaultAsync(x => x.Id == offerId && x.ReviewingPharmacyProfileId == pharmacy.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Donation offer was not found.");

        if (offer.PharmacyReviewStatus is DonationPharmacyReviewStatuses.Rejected or DonationPharmacyReviewStatuses.Received)
        {
            throw new InvalidOperationException("Donation offer can no longer be reviewed by the pharmacy.");
        }
        if (request.Status == DonationPharmacyReviewStatuses.Approved &&
            offer.PharmacyReviewStatus != DonationPharmacyReviewStatuses.Pending)
        {
            throw new InvalidOperationException("Only a pending donation can receive initial pharmacy approval.");
        }
        if (request.Status == DonationPharmacyReviewStatuses.Received &&
            offer.PharmacyReviewStatus != DonationPharmacyReviewStatuses.Approved)
        {
            throw new InvalidOperationException("The pharmacy must approve the donation before confirming physical receipt.");
        }

        var now = DateTime.UtcNow;
        offer.PharmacyReviewStatus = request.Status;
        offer.PharmacyReviewNote = NormalizeOptionalText(request.ReviewNote);
        offer.PharmacyReviewedAtUtc = now;

        if (request.Status == DonationPharmacyReviewStatuses.Rejected)
        {
            offer.Status = DonationOfferStatuses.Rejected;
            offer.ReviewedAtUtc = now;
        }
        else if (request.Status == DonationPharmacyReviewStatuses.Received)
        {
            offer.PharmacyReceivedAtUtc = now;
            offer.Status = DonationOfferStatuses.PendingReview;
        }

        await context.SaveChangesAsync(cancellationToken);

        await notificationService.CreateAsync(
            offer.DonorUserId,
            NotificationTypes.DonationOfferReviewed,
            "تحديث تحقق الصيدلية من التبرع",
            request.Status == DonationPharmacyReviewStatuses.Rejected
                ? $"رفضت {pharmacy.PharmacyName} استلام تبرع {offer.Medicine.Name}. راجع ملاحظة الصيدلية."
                : $"حدّثت {pharmacy.PharmacyName} حالة تحقق تبرع {offer.Medicine.Name}.",
            offer.Id,
            nameof(MedicineDonationOffer),
            cancellationToken);

        if (request.Status == DonationPharmacyReviewStatuses.Received)
        {
            var organizationUserId = offer.TargetOrganizationProfile?.AppUserId
                ?? offer.DonationCampaign?.OrganizationProfile.AppUserId;
            if (organizationUserId.HasValue)
            {
                await notificationService.CreateAsync(
                    organizationUserId.Value,
                    NotificationTypes.DonationOfferCreated,
                    "تبرع دوائي موثّق من صيدلية",
                    $"تحققت {pharmacy.PharmacyName} من تبرع {offer.Medicine.Name} وأصبح جاهزاً لمراجعة الجمعية.",
                    offer.Id,
                    nameof(MedicineDonationOffer),
                    cancellationToken);
            }
        }

        return MapDonationOffer(offer);
    }

    public async Task<MedicineAssistanceRequestDto> CreateAssistanceRequestAsync(
        Guid userId,
        CreateMedicineAssistanceRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureActiveUserAsync(userId, cancellationToken);
        await EnsureMedicineExistsAsync(request.MedicineId, cancellationToken);
        var (organization, campaign) = await ResolveTargetAsync(request.TargetOrganizationId, request.CampaignId, requireDonationEnabled: false, cancellationToken);

        var assistanceRequest = new MedicineAssistanceRequest
        {
            RequestedByUserId = userId,
            MedicineId = request.MedicineId,
            TargetOrganizationProfileId = organization.Id,
            DonationCampaignId = campaign?.Id,
            RequestedPackageCount = request.RequestedPackageCount,
            NeededBeforeUtc = request.NeededBeforeUtc,
            Notes = NormalizeOptionalText(request.Notes),
            Status = MedicineAssistanceRequestStatuses.Open,
            StatusUpdatedAtUtc = DateTime.UtcNow
        };

        await context.MedicineAssistanceRequests.AddAsync(assistanceRequest, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        var medicineName = await context.Medicines
            .Where(x => x.Id == request.MedicineId)
            .Select(x => x.Name)
            .FirstAsync(cancellationToken);

        await notificationService.CreateAsync(
            organization.AppUserId,
            NotificationTypes.AssistanceRequestCreated,
            "طلب مساعدة دوائية جديد",
            $"وصل إلى {organization.OrganizationName} طلب مساعدة جديد لدواء {medicineName}.",
            assistanceRequest.Id,
            nameof(MedicineAssistanceRequest),
            cancellationToken);

        return await GetAssistanceRequestAsync(assistanceRequest.Id, userId, cancellationToken);
    }

    public async Task<IReadOnlyList<MedicineAssistanceRequestDto>> GetMyAssistanceRequestsAsync(
        Guid userId,
        MedicineAssistanceRequestQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureActiveUserAsync(userId, cancellationToken);
        var normalizedTake = NormalizeTake(request.Take);

        var query = context.MedicineAssistanceRequests
            .AsNoTracking()
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
            .Include(x => x.DonationCampaign!)
                .ThenInclude(x => x!.OrganizationProfile)
            .Where(x => x.RequestedByUserId == userId);

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query = query.Where(x => x.Status == request.Status);
        }

        var requests = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(normalizedTake)
            .ToListAsync(cancellationToken);

        return requests.Select(MapAssistanceRequest).ToList();
    }

    private async Task<DonationOfferDto> GetOfferAsync(Guid offerId, Guid userId, CancellationToken cancellationToken)
    {
        var offer = await context.MedicineDonationOffers
            .AsNoTracking()
            .Include(x => x.DonorUser)
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
            .Include(x => x.ReviewingPharmacyProfile)
            .Include(x => x.DonationCampaign!)
                .ThenInclude(x => x!.OrganizationProfile)
            .FirstOrDefaultAsync(x => x.Id == offerId && x.DonorUserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Donation offer was not found.");

        return MapDonationOffer(offer);
    }

    private async Task<PharmacyProfile> GetOwnedPharmacyAsync(Guid userId, CancellationToken cancellationToken)
    {
        var pharmacy = await context.PharmacyProfiles
            .Include(x => x.AppUser)
            .FirstOrDefaultAsync(x => x.AppUserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Pharmacy profile was not found.");

        if (!pharmacy.IsApproved || !pharmacy.AppUser.IsActive)
        {
            throw new UnauthorizedAccessException("Pharmacy account is not active and approved.");
        }

        return pharmacy;
    }

    private async Task<MedicineAssistanceRequestDto> GetAssistanceRequestAsync(Guid requestId, Guid userId, CancellationToken cancellationToken)
    {
        var assistanceRequest = await context.MedicineAssistanceRequests
            .AsNoTracking()
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
            .Include(x => x.DonationCampaign!)
                .ThenInclude(x => x!.OrganizationProfile)
            .FirstOrDefaultAsync(x => x.Id == requestId && x.RequestedByUserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Assistance request was not found.");

        return MapAssistanceRequest(assistanceRequest);
    }

    private async Task EnsureActiveUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("User account is inactive.");
        }
    }

    private async Task EnsureMedicineExistsAsync(Guid medicineId, CancellationToken cancellationToken)
    {
        var exists = await context.Medicines.AnyAsync(x => x.Id == medicineId, cancellationToken);
        if (!exists)
        {
            throw new KeyNotFoundException("Medicine was not found.");
        }
    }

    private async Task<(OrganizationProfile Organization, DonationCampaign? Campaign)> ResolveTargetAsync(
        Guid? targetOrganizationId,
        Guid? campaignId,
        bool requireDonationEnabled,
        CancellationToken cancellationToken)
    {
        DonationCampaign? campaign = null;
        OrganizationProfile? organization = null;

        if (campaignId.HasValue)
        {
            campaign = await context.DonationCampaigns
                .Include(x => x.OrganizationProfile)
                    .ThenInclude(x => x.AppUser)
                .FirstOrDefaultAsync(x => x.Id == campaignId.Value, cancellationToken)
                ?? throw new KeyNotFoundException("Donation campaign was not found.");

            if (campaign.Status != DonationCampaignStatuses.Active)
            {
                throw new InvalidOperationException("Selected donation campaign is not active.");
            }

            if (requireDonationEnabled && !campaign.AcceptsPublicDonations)
            {
                throw new InvalidOperationException("Selected donation campaign does not accept public donations.");
            }

            if (!campaign.OrganizationProfile.IsApproved || !campaign.OrganizationProfile.AppUser.IsActive)
            {
                throw new InvalidOperationException("Selected organization is not available.");
            }

            organization = campaign.OrganizationProfile;
        }

        if (targetOrganizationId.HasValue)
        {
            var selectedOrganization = await context.OrganizationProfiles
                .Include(x => x.AppUser)
                .FirstOrDefaultAsync(x => x.Id == targetOrganizationId.Value, cancellationToken)
                ?? throw new KeyNotFoundException("Target organization was not found.");

            if (!selectedOrganization.IsApproved || !selectedOrganization.AppUser.IsActive)
            {
                throw new InvalidOperationException("Target organization is not available.");
            }

            if (organization is not null && organization.Id != selectedOrganization.Id)
            {
                throw new InvalidOperationException("Campaign does not belong to the selected organization.");
            }

            organization = selectedOrganization;
        }

        if (organization is null)
        {
            throw new InvalidOperationException("A target organization or campaign must be selected.");
        }

        return (organization, campaign);
    }

    private static DonationOfferDto MapDonationOffer(MedicineDonationOffer offer) =>
        new()
        {
            OfferId = offer.Id,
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
            PackageCount = offer.PackageCount,
            ExpiryDateUtc = offer.ExpiryDateUtc,
            IsSealed = offer.IsSealed,
            Status = offer.Status,
            Notes = offer.Notes,
            ReviewNote = offer.ReviewNote,
            PharmacyReviewStatus = offer.PharmacyReviewStatus,
            PharmacyReviewNote = offer.PharmacyReviewNote,
            CreatedAtUtc = offer.CreatedAtUtc,
            ReviewedAtUtc = offer.ReviewedAtUtc,
            ReceivedAtUtc = offer.ReceivedAtUtc,
            PharmacyReviewedAtUtc = offer.PharmacyReviewedAtUtc,
            PharmacyReceivedAtUtc = offer.PharmacyReceivedAtUtc
        };

    private static MedicineAssistanceRequestDto MapAssistanceRequest(MedicineAssistanceRequest assistanceRequest) =>
        new()
        {
            RequestId = assistanceRequest.Id,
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

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}


