using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Account;
using PharmacyProjectGRA.Application.Validation;

namespace PharmacyProjectGRA.Application.Validators.Account;

public class UpdateAccountProfileRequestValidator : AbstractValidator<UpdateAccountProfileRequest>
{
    public UpdateAccountProfileRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().Length(2, 150)
            .Must(FieldValidation.IsValidPersonName).WithMessage("Full name contains invalid characters.");
        RuleFor(x => x.PhoneNumber).MaximumLength(30)
            .Must(FieldValidation.IsValidSyrianPhoneNumber).WithMessage("Phone number is invalid.")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));
    }
}
