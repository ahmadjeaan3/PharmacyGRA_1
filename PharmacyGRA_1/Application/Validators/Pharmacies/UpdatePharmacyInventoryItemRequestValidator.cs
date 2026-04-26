using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class UpdatePharmacyInventoryItemRequestValidator : AbstractValidator<UpdatePharmacyInventoryItemRequest>
{
    public UpdatePharmacyInventoryItemRequestValidator()
    {
        RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LowStockThreshold).InclusiveBetween(0, 100000);
    }
}
