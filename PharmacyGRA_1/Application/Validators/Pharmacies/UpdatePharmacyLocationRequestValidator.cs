using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class UpdatePharmacyLocationRequestValidator : AbstractValidator<UpdatePharmacyLocationRequest>
{
    public UpdatePharmacyLocationRequestValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
        RuleFor(x => x.AccuracyMeters)
            .InclusiveBetween(1, 10000)
            .When(x => x.AccuracyMeters.HasValue);
        RuleFor(x => x.City).MaximumLength(100);
        RuleFor(x => x.Area).MaximumLength(100);
        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.TimeZoneId).MaximumLength(100);
    }
}
