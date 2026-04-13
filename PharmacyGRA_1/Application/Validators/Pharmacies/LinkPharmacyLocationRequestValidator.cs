using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class LinkPharmacyLocationRequestValidator : AbstractValidator<LinkPharmacyLocationRequest>
{
    public LinkPharmacyLocationRequestValidator()
    {
        RuleFor(x => x.PlaceId).NotEmpty().MaximumLength(150);
    }
}
