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
    public async Task<DonationOfferDto> CreateDonationOfferAsync(
        Guid userId,
        CreateMedicineDonationOfferRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureActiveUserAsync(userId, cancellationToken);
        await EnsureMedicineExistsAsync(request.MedicineId, cancellationToken);
        var (organization, campaign) = await ResolveTargetAsync(request.TargetOrganizationId, request.CampaignId, requireDonationEnabled: true, cancellationToken);

        var offer = new MedicineDonationOffer
        {
            DonorUserId = userId,
            MedicineId = request.MedicineId,
            TargetOrganizationProfileId = organization.Id,
            DonationCampaignId = campaign?.Id,
            PackageCount = request.PackageCount,
            ExpiryDateUtc = request.ExpiryDateUtc,
            IsSealed = request.IsSealed,
            Notes = NormalizeOptionalText(request.Notes),
            Status = DonationOfferStatuses.PendingReview
        };

        await context.MedicineDonationOffers.AddAsync(offer, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        var medicineName = await context.Medicines
            .Where(x => x.Id == request.MedicineId)
            .Select(x => x.Name)
            .FirstAsync(cancellationToken);

        await notificationService.CreateAsync(
            organization.AppUserId,
            NotificationTypes.DonationOfferCreated,
            "New medicine donation offer",
            $"A new donation offer for {medicineName} was submitted to {organization.OrganizationName}.",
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
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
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
            "New medicine assistance request",
            $"A new assistance request for {medicineName} was submitted to {organization.OrganizationName}.",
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
            .Include(x => x.Medicine)
            .Include(x => x.TargetOrganizationProfile)
            .Include(x => x.DonationCampaign!)
                .ThenInclude(x => x!.OrganizationProfile)
            .FirstOrDefaultAsync(x => x.Id == offerId && x.DonorUserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Donation offer was not found.");

        return MapDonationOffer(offer);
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
            MedicineId = offer.MedicineId,
            MedicineName = offer.Medicine.Name,
            ScientificName = offer.Medicine.ScientificName,
            TargetOrganizationId = offer.TargetOrganizationProfileId ?? offer.DonationCampaign?.OrganizationProfileId,
            TargetOrganizationName = offer.TargetOrganizationProfile?.OrganizationName ?? offer.DonationCampaign?.OrganizationProfile.OrganizationName,
            CampaignId = offer.DonationCampaignId,
            CampaignTitle = offer.DonationCampaign?.Title,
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


