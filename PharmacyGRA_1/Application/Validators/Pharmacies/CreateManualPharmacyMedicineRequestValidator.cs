using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class CreateManualPharmacyMedicineRequestValidator : AbstractValidator<CreateManualPharmacyMedicineRequest>
{
    public CreateManualPharmacyMedicineRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Barcode).MaximumLength(64).Matches("^[0-9A-Za-z-]+$").When(x => !string.IsNullOrWhiteSpace(x.Barcode));
        RuleFor(x => x.ScientificName).MaximumLength(2000);
        RuleFor(x => x.ArabicName).MaximumLength(500);
        RuleFor(x => x.ArabicScientificName).MaximumLength(2000);
        RuleFor(x => x.Manufacturer).MaximumLength(200);
        RuleFor(x => x.DosageForm).MaximumLength(100);
        RuleFor(x => x.PackageSize).MaximumLength(100);
        RuleFor(x => x.Capacity).MaximumLength(100);
        RuleFor(x => x.Composition).MaximumLength(2000);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LowStockThreshold).InclusiveBetween(0, 100000);
    }
}
