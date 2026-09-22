using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Organizations;
using PharmacyProjectGRA.Application.Validation;
namespace PharmacyProjectGRA.Application.Validators.Organizations;

public class UpdateOrganizationProfileRequestValidator : AbstractValidator<UpdateOrganizationProfileRequest>
{
    public UpdateOrganizationProfileRequestValidator()
    {
        RuleFor(x => x.OrganizationName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.RegistrationNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(30)
            .Must(FieldValidation.IsValidSyrianPhoneNumber).WithMessage("Phone number is invalid.");
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Area).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
    }
}
