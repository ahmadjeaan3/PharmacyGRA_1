namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyRequestDetailsDto : PharmacyRequestSummaryDto
{
    public string PharmacyName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string? PharmacyResponseNote { get; set; }
    public DateTime? RespondedAtUtc { get; set; }
    public DateTime? FulfilledAtUtc { get; set; }
    public bool IsMedicineCurrentlyAvailable { get; set; }
    public int CurrentInventoryQuantity { get; set; }
}
