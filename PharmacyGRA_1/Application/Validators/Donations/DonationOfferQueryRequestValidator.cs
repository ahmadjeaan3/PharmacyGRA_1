using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Donations;
using PharmacyProjectGRA.Domain.Constants;
namespace PharmacyProjectGRA.Application.Validators.Donations;

public class DonationOfferQueryRequestValidator : AbstractValidator<DonationOfferQueryRequest>
{
    public DonationOfferQueryRequestValidator()
    {
        RuleFor(x => x.Take).InclusiveBetween(1, 100);
        RuleFor(x => x.Status)
            .Must(status => string.IsNullOrWhiteSpace(status) || DonationOfferStatuses.All.Contains(status))
            .WithMessage("Donation offer status is invalid.");
    }
}
