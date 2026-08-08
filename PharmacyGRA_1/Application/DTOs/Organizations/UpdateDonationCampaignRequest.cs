namespace PharmacyProjectGRA.Application.DTOs.Organizations;

public class UpdateDonationCampaignRequest
{
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? RequestedMedicinesSummary { get; set; }

    public string? City { get; set; }

    public string? Area { get; set; }

    public bool IsUrgent { get; set; }

    public bool AcceptsPublicDonations { get; set; }

    public DateTime? StartsAtUtc { get; set; }

    public DateTime? EndsAtUtc { get; set; }
}