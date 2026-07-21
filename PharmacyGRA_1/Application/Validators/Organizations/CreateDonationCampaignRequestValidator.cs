using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Organizations;
namespace PharmacyProjectGRA.Application.Validators.Organizations;

public class CreateDonationCampaignRequestValidator : AbstractValidator<CreateDonationCampaignRequest>
{
    public CreateDonationCampaignRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.RequestedMedicinesSummary).MaximumLength(2000);
        RuleFor(x => x.City).MaximumLength(100);
        RuleFor(x => x.Area).MaximumLength(100);
        RuleFor(x => x)
            .Must(x => !x.StartsAtUtc.HasValue || !x.EndsAtUtc.HasValue || x.EndsAtUtc.Value > x.StartsAtUtc.Value)
            .WithMessage("Campaign end date must be later than the start date.");
    }
}
