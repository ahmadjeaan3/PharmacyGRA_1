using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Auth;

namespace PharmacyProjectGRA.Application.Validators.Auth;

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .MaximumLength(256)
            .EmailAddress();
        RuleFor(x => x.Token)
            .NotEmpty()
            .MaximumLength(4096);
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .Matches(@"[A-Z]")
            .Matches(@"[a-z]")
            .Matches(@"\d")
            .Matches(@"[^a-zA-Z0-9]");
        RuleFor(x => x.ConfirmNewPassword)
            .Equal(x => x.NewPassword)
            .WithMessage("Password confirmation does not match.");
    }
}
