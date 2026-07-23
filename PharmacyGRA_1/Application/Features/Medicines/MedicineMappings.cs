using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.Features.Medicines.Commands;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Application.Features.Medicines;

public static class MedicineMappings
{
    public static CreateMedicineCommand ToCommand(this CreateMedicineRequest request) =>
        new(
            request.Name.Trim(),
            Normalize(request.ScientificName),
            request.PurchasePrice,
            request.SellingPrice,
            request.QuantityInStock,
            Normalize(request.Manufacturer),
            Normalize(request.DosageForm),
            Normalize(request.PackageSize),
            Normalize(request.Capacity),
            Normalize(request.Composition),
            Normalize(request.Description),
            request.RequiresPrescription);

    public static Medicine ToEntity(this CreateMedicineCommand command) =>
        new()
        {
            Name = command.Name,
            ScientificName = command.ScientificName,
            PurchasePrice = command.PurchasePrice,
            SellingPrice = command.SellingPrice,
            QuantityInStock = command.QuantityInStock,
            Manufacturer = command.Manufacturer,
            DosageForm = command.DosageForm,
            PackageSize = command.PackageSize,
            Capacity = command.Capacity,
            Composition = command.Composition,
            Description = command.Description,
            RequiresPrescription = command.RequiresPrescription
        };

    public static MedicineDto ToDto(this Medicine medicine) =>
        new()
        {
            Id = medicine.Id,
            Name = medicine.Name,
            ScientificName = medicine.ScientificName,
            PurchasePrice = medicine.PurchasePrice,
            SellingPrice = medicine.SellingPrice,
            QuantityInStock = medicine.QuantityInStock,
            Manufacturer = medicine.Manufacturer,
            DosageForm = medicine.DosageForm,
            PackageSize = medicine.PackageSize,
            Capacity = medicine.Capacity,
            Composition = medicine.Composition,
            Description = medicine.Description,
            RequiresPrescription = medicine.RequiresPrescription
        };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
