using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Users;

public class UserLocationUpdateRequestValidator : AbstractValidator<UserLocationUpdateRequest>
{
    public UserLocationUpdateRequestValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
        RuleFor(x => x.AccuracyMeters)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(100000)
            .When(x => x.AccuracyMeters.HasValue);
        RuleFor(x => x.Source)
            .Must(x => string.IsNullOrWhiteSpace(x) || UserLocationSources.TryNormalize(x, out _))
            .WithMessage("Invalid user location source.");
    }
}
