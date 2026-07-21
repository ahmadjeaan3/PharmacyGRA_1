using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Organizations;
using PharmacyProjectGRA.Domain.Constants;
namespace PharmacyProjectGRA.Application.Validators.Organizations;

public class UpdateDonationCampaignStatusRequestValidator : AbstractValidator<UpdateDonationCampaignStatusRequest>
{
    public UpdateDonationCampaignStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(status => DonationCampaignStatuses.All.Contains(status))
            .WithMessage("Campaign status is invalid.");
    }
}
