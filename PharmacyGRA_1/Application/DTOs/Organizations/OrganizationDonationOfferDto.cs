namespace PharmacyProjectGRA.Application.DTOs.Organizations;

public class OrganizationDonationOfferDto
{
    public Guid OfferId { get; set; }
    public Guid DonorUserId { get; set; }
    public string DonorFullName { get; set; } = string.Empty;
    public string? DonorPhoneNumber { get; set; }
    public Guid MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string? ScientificName { get; set; }
    public Guid? TargetOrganizationId { get; set; }
    public string? TargetOrganizationName { get; set; }
    public Guid? CampaignId { get; set; }
    public string? CampaignTitle { get; set; }
    public Guid? ReviewingPharmacyId { get; set; }
    public string ReviewingPharmacyName { get; set; } = string.Empty;
    public string DonationImageUrl { get; set; } = string.Empty;
    public string PharmacyReviewStatus { get; set; } = string.Empty;
    public string? PharmacyReviewNote { get; set; }
    public DateTime? PharmacyReceivedAtUtc { get; set; }
    public int PackageCount { get; set; }
    public DateTime? ExpiryDateUtc { get; set; }
    public bool IsSealed { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime? ReceivedAtUtc { get; set; }
}
