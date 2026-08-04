namespace PharmacyProjectGRA.Application.DTOs.Medicines;

public class MedicineAlternativeSuggestionDto
{
    public Guid MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string? ArabicMedicineName { get; set; }
    public string MedicineDisplayName { get; set; } = string.Empty;
    public string? ScientificName { get; set; }
    public string? ArabicScientificName { get; set; }
    public string? Composition { get; set; }
    public string? DosageForm { get; set; }
    public string? Manufacturer { get; set; }
    public string? Capacity { get; set; }
}
