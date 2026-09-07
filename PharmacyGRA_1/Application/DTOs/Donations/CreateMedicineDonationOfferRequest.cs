namespace PharmacyProjectGRA.Application.DTOs.Donations;

public class CreateMedicineDonationOfferRequest
{
    public Guid MedicineId { get; set; }
    public Guid ReviewingPharmacyId { get; set; }
    public Guid? TargetOrganizationId { get; set; }
    public Guid? CampaignId { get; set; }
    public int PackageCount { get; set; }
    public DateTime? ExpiryDateUtc { get; set; }
    public bool IsSealed { get; set; }
    public string? Notes { get; set; }
    public byte[] ImageData { get; set; } = [];
    public string ImageContentType { get; set; } = string.Empty;
    public string ImageFileName { get; set; } = string.Empty;
}
