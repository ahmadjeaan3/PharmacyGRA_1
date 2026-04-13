using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Users;

namespace PharmacyProjectGRA.Application.Validators.Users;

public class UserLocationUpdateRequestValidator : AbstractValidator<UserLocationUpdateRequest>
{
    public UserLocationUpdateRequestValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
    }
}
