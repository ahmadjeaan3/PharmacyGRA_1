using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Medicines;

namespace PharmacyProjectGRA.Application.Validators.Medicines;

public class CreateMedicineRequestValidator : AbstractValidator<CreateMedicineRequest>
{
    public CreateMedicineRequestValidator()
    {
        RuleFor(x => x.Name)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithMessage("Medicine name is required.")
            .MaximumLength(500);
        RuleFor(x => x.Barcode).MaximumLength(64).Matches("^[0-9A-Za-z-]+$").When(x => !string.IsNullOrWhiteSpace(x.Barcode));
        RuleFor(x => x.ScientificName).MaximumLength(2000);
        RuleFor(x => x.ArabicName).MaximumLength(500);
        RuleFor(x => x.ArabicScientificName).MaximumLength(2000);
        RuleFor(x => x.PurchasePrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SellingPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.QuantityInStock).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Manufacturer).MaximumLength(200);
        RuleFor(x => x.DosageForm).MaximumLength(100);
        RuleFor(x => x.PackageSize).MaximumLength(100);
        RuleFor(x => x.Capacity).MaximumLength(100);
        RuleFor(x => x.Composition).MaximumLength(2000);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}
