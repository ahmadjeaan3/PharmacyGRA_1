using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Auth;
using PharmacyProjectGRA.Application.Validation;

namespace PharmacyProjectGRA.Application.Validators.Auth;

public class RegisterUserRequestValidator : AbstractValidator<RegisterUserRequest>
{
    public RegisterUserRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().Length(2, 150)
            .Must(FieldValidation.IsValidPersonName).WithMessage("Full name contains invalid characters.");
        RuleFor(x => x.Email).NotEmpty().MaximumLength(254).EmailAddress();
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches(@"\d").WithMessage("Password must contain at least one digit.")
            .Matches(@"[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character.");
        RuleFor(x => x.ConfirmPassword).Equal(x => x.Password);
        RuleFor(x => x.PhoneNumber).MaximumLength(30)
            .Must(FieldValidation.IsValidSyrianPhoneNumber).WithMessage("Phone number is invalid.")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));
    }
}
