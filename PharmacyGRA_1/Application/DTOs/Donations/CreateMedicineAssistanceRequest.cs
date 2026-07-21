namespace PharmacyProjectGRA.Application.DTOs.Donations;

public class CreateMedicineAssistanceRequest
{
    public Guid MedicineId { get; set; }
    public Guid? TargetOrganizationId { get; set; }
    public Guid? CampaignId { get; set; }
    public int RequestedPackageCount { get; set; }
    public DateTime? NeededBeforeUtc { get; set; }
    public string? Notes { get; set; }
}
