using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Admin;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Organizations;

public class ReviewOrganizationVerificationRequestValidator : AbstractValidator<ReviewOrganizationVerificationRequest>
{
    public ReviewOrganizationVerificationRequestValidator()
    {
        RuleFor(x => x.VerificationStatus)
            .NotEmpty()
            .Must(status => status is OrganizationVerificationStatuses.Approved or OrganizationVerificationStatuses.NeedsUpdate or OrganizationVerificationStatuses.Rejected)
            .WithMessage("Verification status must be Approved, NeedsUpdate, or Rejected.");

        RuleFor(x => x.VerificationNotes)
            .NotEmpty()
            .MinimumLength(10)
            .WithMessage("A manual review note of at least 10 characters is required.")
            .MaximumLength(2000);
    }
}
