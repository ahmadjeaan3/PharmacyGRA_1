namespace PharmacyProjectGRA.Application.Features.Medicines.Commands;

public record CreateMedicineCommand(
    string Name,
    string? Barcode,
    string? ArabicName,
    string? ScientificName,
    string? ArabicScientificName,
    decimal PurchasePrice,
    decimal SellingPrice,
    int QuantityInStock,
    string? Manufacturer,
    string? DosageForm,
    string? PackageSize,
    string? Capacity,
    string? Composition,
    string? Description,
    bool RequiresPrescription);
