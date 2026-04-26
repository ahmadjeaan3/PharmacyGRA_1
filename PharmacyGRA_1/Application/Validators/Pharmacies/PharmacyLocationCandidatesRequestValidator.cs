using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class PharmacyLocationCandidatesRequestValidator : AbstractValidator<PharmacyLocationCandidatesRequest>
{
    public PharmacyLocationCandidatesRequestValidator()
    {
        RuleFor(x => x.RadiusInMeters).InclusiveBetween(50, 5000);
        RuleFor(x => x.Take).InclusiveBetween(1, 10);
        RuleFor(x => x.Latitude)
            .InclusiveBetween(-90, 90)
            .When(x => x.Latitude.HasValue);
        RuleFor(x => x.Longitude)
            .InclusiveBetween(-180, 180)
            .When(x => x.Longitude.HasValue);
        RuleFor(x => x)
            .Must(x => x.Latitude.HasValue == x.Longitude.HasValue)
            .WithMessage("Latitude and longitude must be provided together.");
    }
}
