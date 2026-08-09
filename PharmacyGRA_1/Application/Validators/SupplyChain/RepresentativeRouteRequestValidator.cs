using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.SupplyChain;

namespace PharmacyProjectGRA.Application.Validators.SupplyChain;

public sealed class RepresentativeRouteRequestValidator : AbstractValidator<RepresentativeRouteRequest>
{
    public RepresentativeRouteRequestValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
    }
}
