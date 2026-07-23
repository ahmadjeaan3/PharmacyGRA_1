using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Account;

namespace PharmacyProjectGRA.Application.Validators.Account;

public class UpdateAccountProfileRequestValidator : AbstractValidator<UpdateAccountProfileRequest>
{
    public UpdateAccountProfileRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.PhoneNumber).MaximumLength(30);
    }
}
