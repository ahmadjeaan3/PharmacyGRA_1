using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Users;

public class UserNearbyPharmaciesRequestValidator : AbstractValidator<UserNearbyPharmaciesRequest>
{
    public UserNearbyPharmaciesRequestValidator()
    {
        RuleFor(x => x.RadiusInMeters).InclusiveBetween(100, 50000);
        RuleFor(x => x.Take).InclusiveBetween(1, 50);
        RuleFor(x => x.ExternalTake).InclusiveBetween(1, 20);
        RuleFor(x => x.SortBy)
            .NotEmpty()
            .Must(sortBy => SearchSortByOptions.All.Contains(sortBy))
            .WithMessage("SortBy value is not supported.");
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
