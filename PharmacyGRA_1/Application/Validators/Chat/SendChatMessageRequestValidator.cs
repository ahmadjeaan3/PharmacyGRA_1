using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Chat;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Chat;

public class SendChatMessageRequestValidator : AbstractValidator<SendChatMessageRequest>
{
    public SendChatMessageRequestValidator()
    {
        RuleFor(x => x.Message)
            .NotEmpty()
            .MinimumLength(2)
            .WithMessage("يجب أن تتكون الرسالة من حرفين على الأقل.")
            .MaximumLength(2000);

        RuleFor(x => x.Latitude)
            .InclusiveBetween(-90, 90)
            .When(x => x.Latitude.HasValue);

        RuleFor(x => x.Longitude)
            .InclusiveBetween(-180, 180)
            .When(x => x.Longitude.HasValue);

        RuleFor(x => x)
            .Must(x => x.Latitude.HasValue == x.Longitude.HasValue)
            .WithMessage("Latitude and longitude must be sent together.");

        RuleFor(x => x.RadiusInMeters)
            .InclusiveBetween(100, 50000)
            .When(x => x.RadiusInMeters.HasValue);

        RuleFor(x => x.Take)
            .InclusiveBetween(1, 10)
            .When(x => x.Take.HasValue);

        RuleFor(x => x.SortBy)
            .Must(value => string.IsNullOrWhiteSpace(value) || SearchSortByOptions.All.Any(option => option.Equals(value, StringComparison.OrdinalIgnoreCase)))
            .WithMessage("SortBy is not supported.");

        RuleFor(x => x.Source)
            .Must(value => string.IsNullOrWhiteSpace(value) || UserLocationSources.TryNormalize(value, out _))
            .WithMessage("Invalid user location source.");
    }
}
