using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class UpdatePharmacyProfileRequestValidator : AbstractValidator<UpdatePharmacyProfileRequest>
{
    public UpdatePharmacyProfileRequestValidator()
    {
        RuleFor(x => x.PharmacyName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Area).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(300);
        RuleFor(x => x.TimeZoneId).MaximumLength(100);
    }
}
