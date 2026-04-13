using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Users;

namespace PharmacyProjectGRA.Application.Validators.Users;

public class RatePharmacyRequestValidator : AbstractValidator<RatePharmacyRequest>
{
    public RatePharmacyRequestValidator()
    {
        RuleFor(x => x.Score).InclusiveBetween(1, 5);
        RuleFor(x => x.Comment).MaximumLength(1000);
    }
}
