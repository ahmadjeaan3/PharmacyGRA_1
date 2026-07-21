namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class RespondToMedicineRequestRequest
{
    public string Status { get; set; } = string.Empty;
    public string? PharmacyResponseNote { get; set; }
    public Guid? SuggestedAlternativeMedicineId { get; set; }
}
