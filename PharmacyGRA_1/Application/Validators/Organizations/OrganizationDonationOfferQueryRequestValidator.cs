using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Organizations;
using PharmacyProjectGRA.Domain.Constants;
namespace PharmacyProjectGRA.Application.Validators.Organizations;

public class OrganizationDonationOfferQueryRequestValidator : AbstractValidator<OrganizationDonationOfferQueryRequest>
{
    public OrganizationDonationOfferQueryRequestValidator()
    {
        RuleFor(x => x.Take).InclusiveBetween(1, 100);
        RuleFor(x => x.Status)
            .Must(status => string.IsNullOrWhiteSpace(status) || DonationOfferStatuses.All.Contains(status))
            .WithMessage("Donation offer status is invalid.");
    }
}
