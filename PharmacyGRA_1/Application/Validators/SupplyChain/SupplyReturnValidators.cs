using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.SupplyChain;

namespace PharmacyProjectGRA.Application.Validators.SupplyChain;

public sealed class CreateSupplyReturnRequestValidator : AbstractValidator<CreateSupplyReturnRequest>
{
    public CreateSupplyReturnRequestValidator()
    {
        RuleFor(x => x.OrderItemId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(3).MaximumLength(1000);
    }
}

public sealed class ReviewSupplyReturnRequestValidator : AbstractValidator<ReviewSupplyReturnRequest>
{
    public ReviewSupplyReturnRequestValidator()
    {
        RuleFor(x => x.Status).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}
