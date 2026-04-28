using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Chat;

namespace PharmacyProjectGRA.Application.Validators.Chat;

public class StartChatSessionRequestValidator : AbstractValidator<StartChatSessionRequest>
{
    public StartChatSessionRequestValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(200)
            .When(x => !string.IsNullOrWhiteSpace(x.Title));
    }
}
