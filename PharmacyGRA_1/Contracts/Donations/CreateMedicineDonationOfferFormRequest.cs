namespace PharmacyProjectGRA.Api.Contracts.Donations;

public sealed class CreateMedicineDonationOfferFormRequest
{
    public Guid MedicineId { get; set; }
    public Guid ReviewingPharmacyId { get; set; }
    public Guid? TargetOrganizationId { get; set; }
    public Guid? CampaignId { get; set; }
    public int PackageCount { get; set; }
    public DateTime? ExpiryDateUtc { get; set; }
    public bool IsSealed { get; set; }
    public string? Notes { get; set; }
    public IFormFile? Image { get; set; }
}
