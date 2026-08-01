using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Donations;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Donations;

public class PharmacyDonationReviewRequestValidator : AbstractValidator<PharmacyDonationReviewRequest>
{
    public PharmacyDonationReviewRequestValidator()
    {
        RuleFor(x => x.Status)
            .Must(status => status is DonationPharmacyReviewStatuses.Approved
                or DonationPharmacyReviewStatuses.Rejected
                or DonationPharmacyReviewStatuses.Received)
            .WithMessage("Unsupported pharmacy review status.");
        RuleFor(x => x.ReviewNote).MaximumLength(1000);
    }
}
