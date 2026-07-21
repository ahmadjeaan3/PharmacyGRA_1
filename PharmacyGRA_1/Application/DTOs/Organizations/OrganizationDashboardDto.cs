namespace PharmacyProjectGRA.Application.DTOs.Organizations;

public class OrganizationDashboardDto
{
    public Guid OrganizationId { get; set; }
    public Guid OwnerUserId { get; set; }
    public string OwnerFullName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsApproved { get; set; }
    public string VerificationStatus { get; set; } = string.Empty;
    public string? VerificationNotes { get; set; }
    public DateTime? VerificationSubmittedAtUtc { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public int VerificationDocumentsCount { get; set; }
    public int TotalCampaignsCount { get; set; }
    public int ActiveCampaignsCount { get; set; }
    public int PendingDonationOffersCount { get; set; }
    public int OpenAssistanceRequestsCount { get; set; }
    public IReadOnlyList<DonationCampaignDto> RecentCampaigns { get; set; } = [];
}
