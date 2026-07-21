namespace PharmacyProjectGRA.Application.DTOs.Donations;

public class MedicineAssistanceRequestDto
{
    public Guid RequestId { get; set; }
    public Guid MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string? ScientificName { get; set; }
    public Guid? TargetOrganizationId { get; set; }
    public string? TargetOrganizationName { get; set; }
    public Guid? CampaignId { get; set; }
    public string? CampaignTitle { get; set; }
    public int RequestedPackageCount { get; set; }
    public DateTime? NeededBeforeUtc { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string? ResponseNote { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? StatusUpdatedAtUtc { get; set; }
    public DateTime? FulfilledAtUtc { get; set; }
}
