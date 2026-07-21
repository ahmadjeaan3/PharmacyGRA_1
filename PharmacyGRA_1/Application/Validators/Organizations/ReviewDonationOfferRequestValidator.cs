using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Organizations;
using PharmacyProjectGRA.Domain.Constants;
namespace PharmacyProjectGRA.Application.Validators.Organizations;

public class ReviewDonationOfferRequestValidator : AbstractValidator<ReviewDonationOfferRequest>
{
    public ReviewDonationOfferRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(status => status is DonationOfferStatuses.Approved or DonationOfferStatuses.Rejected or DonationOfferStatuses.Received)
            .WithMessage("Only Approved, Rejected, or Received are valid review statuses.");
        RuleFor(x => x.ReviewNote).MaximumLength(1000);
    }
}
