namespace PharmacyProjectGRA.Application.DTOs.Medicines;

public class MedicineDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string? ArabicName { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? ScientificName { get; set; }
    public string? ArabicScientificName { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public string? ImageUrl { get; set; }
    public int QuantityInStock { get; set; }
    public string? Manufacturer { get; set; }
    public string? DosageForm { get; set; }
    public string? PackageSize { get; set; }
    public string? Capacity { get; set; }
    public string? Composition { get; set; }
    public string? Description { get; set; }
    public bool RequiresPrescription { get; set; }
    public IReadOnlyList<MedicineAliasDto> Aliases { get; set; } = [];
}
