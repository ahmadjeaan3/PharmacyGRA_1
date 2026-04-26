using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class UpsertPharmacyInventoryRequestValidator : AbstractValidator<UpsertPharmacyInventoryRequest>
{
    public UpsertPharmacyInventoryRequestValidator()
    {
        RuleFor(x => x.MedicineId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LowStockThreshold).InclusiveBetween(0, 100000);
    }
}
