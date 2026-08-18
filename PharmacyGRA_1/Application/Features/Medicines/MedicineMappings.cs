using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.Features.Medicines.Commands;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Application.Features.Medicines;

public static class MedicineMappings
{
    public static CreateMedicineCommand ToCommand(this CreateMedicineRequest request) =>
        new(
            request.Name.Trim(),
            Normalize(request.Barcode),
            Normalize(request.ArabicName),
            Normalize(request.ScientificName),
            Normalize(request.ArabicScientificName),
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
            Barcode = command.Barcode,
            ArabicName = command.ArabicName,
            ArabicNameNormalized = NormalizeForSearch(command.ArabicName),
            ScientificName = command.ScientificName,
            ArabicScientificName = command.ArabicScientificName,
            ArabicScientificNameNormalized = NormalizeForSearch(command.ArabicScientificName),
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
            Barcode = medicine.Barcode,
            ArabicName = medicine.ArabicName,
            DisplayName = medicine.ArabicName ?? medicine.Name,
            ScientificName = medicine.ScientificName,
            ArabicScientificName = medicine.ArabicScientificName,
            PurchasePrice = medicine.PurchasePrice,
            SellingPrice = medicine.SellingPrice,
            ImageUrl = medicine.ImageUrl,
            QuantityInStock = medicine.QuantityInStock,
            Manufacturer = medicine.Manufacturer,
            DosageForm = medicine.DosageForm,
            PackageSize = medicine.PackageSize,
            Capacity = medicine.Capacity,
            Composition = medicine.Composition,
            Description = medicine.Description,
            RequiresPrescription = medicine.RequiresPrescription,
            Aliases = medicine.Aliases
                .OrderByDescending(x => x.IsVerified)
                .ThenBy(x => x.Language)
                .ThenBy(x => x.Value)
                .Select(x => new MedicineAliasDto
                {
                    Id = x.Id,
                    Value = x.Value,
                    Language = x.Language,
                    AliasType = x.AliasType,
                    Source = x.Source,
                    IsVerified = x.IsVerified
                })
                .ToList()
        };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeForSearch(string? value)
    {
        var normalized = MedicineNameNormalizer.Normalize(value);
        return normalized.Length == 0 ? null : normalized;
    }
}
