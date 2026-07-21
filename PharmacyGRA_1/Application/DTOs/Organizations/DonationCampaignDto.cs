namespace PharmacyProjectGRA.Application.DTOs.Organizations;

public class DonationCampaignDto
{
    public Guid CampaignId { get; set; }
    public Guid OrganizationId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? RequestedMedicinesSummary { get; set; }
    public string? City { get; set; }
    public string? Area { get; set; }
    public bool IsUrgent { get; set; }
    public bool AcceptsPublicDonations { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
