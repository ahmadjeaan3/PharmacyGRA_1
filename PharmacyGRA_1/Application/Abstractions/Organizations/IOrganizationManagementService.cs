using PharmacyProjectGRA.Application.DTOs.Organizations;

namespace PharmacyProjectGRA.Application.Abstractions.Organizations;

public interface IOrganizationManagementService
{
    Task<OrganizationDashboardDto> GetMyOrganizationAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<OrganizationDashboardDto> UpdateMyProfileAsync(
        Guid userId,
        UpdateOrganizationProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<OrganizationVerificationSummaryDto> GetMyVerificationAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<OrganizationVerificationSummaryDto>
        UploadVerificationDocumentAsync(
            Guid userId,
            string documentType,
            string originalFileName,
            string? contentType,
            long fileSizeBytes,
            Stream content,
            CancellationToken cancellationToken = default);

    Task<OrganizationVerificationDocumentFileDto>
        GetMyVerificationDocumentAsync(
            Guid userId,
            Guid documentId,
            CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DonationCampaignDto>>
        GetMyCampaignsAsync(
            Guid userId,
            string? status,
            int take,
            CancellationToken cancellationToken = default);

    Task<DonationCampaignDto> CreateCampaignAsync(
        Guid userId,
        CreateDonationCampaignRequest request,
        CancellationToken cancellationToken = default);

    Task<DonationCampaignDto> UpdateCampaignAsync(
        Guid userId,
        Guid campaignId,
        UpdateDonationCampaignRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteCampaignAsync(
        Guid userId,
        Guid campaignId,
        CancellationToken cancellationToken = default);

    Task<DonationCampaignDto> UpdateCampaignStatusAsync(
        Guid userId,
        Guid campaignId,
        UpdateDonationCampaignStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrganizationDonationOfferDto>>
        GetMyDonationOffersAsync(
            Guid userId,
            OrganizationDonationOfferQueryRequest request,
            CancellationToken cancellationToken = default);

    Task<OrganizationDonationOfferDto>
        ReviewDonationOfferAsync(
            Guid userId,
            Guid offerId,
            ReviewDonationOfferRequest request,
            CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrganizationAssistanceRequestDto>>
        GetMyAssistanceRequestsAsync(
            Guid userId,
            OrganizationAssistanceRequestQueryRequest request,
            CancellationToken cancellationToken = default);

    Task<OrganizationAssistanceRequestDto>
        UpdateAssistanceRequestStatusAsync(
            Guid userId,
            Guid requestId,
            UpdateAssistanceRequestStatusRequest request,
            CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrganizationSummaryDto>>
        GetApprovedOrganizationsAsync(
            CancellationToken cancellationToken = default);

    Task<OrganizationDetailsDto?>
        GetOrganizationDetailsAsync(
            Guid organizationId,
            CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DonationCampaignDto>>
        GetActiveCampaignsAsync(
            Guid? organizationId,
            int take,
            CancellationToken cancellationToken = default);
}