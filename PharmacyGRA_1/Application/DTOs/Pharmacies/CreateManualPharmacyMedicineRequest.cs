namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class CreateManualPharmacyMedicineRequest : UpdatePharmacyInventoryItemRequest
{
    public string Name { get; set; } = string.Empty;
    public string? ScientificName { get; set; }
    public string? Manufacturer { get; set; }
    public string? DosageForm { get; set; }
    public string? PackageSize { get; set; }
    public string? Capacity { get; set; }
    public string? Composition { get; set; }
    public string? Description { get; set; }
    public bool RequiresPrescription { get; set; }
}
