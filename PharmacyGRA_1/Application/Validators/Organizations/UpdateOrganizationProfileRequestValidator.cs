using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Organizations;
namespace PharmacyProjectGRA.Application.Validators.Organizations;

public class UpdateOrganizationProfileRequestValidator : AbstractValidator<UpdateOrganizationProfileRequest>
{
    public UpdateOrganizationProfileRequestValidator()
    {
        RuleFor(x => x.OrganizationName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.RegistrationNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(30);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Area).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
    }
}
