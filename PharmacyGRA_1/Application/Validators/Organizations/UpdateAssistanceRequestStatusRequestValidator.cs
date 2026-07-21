using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Organizations;
using PharmacyProjectGRA.Domain.Constants;
namespace PharmacyProjectGRA.Application.Validators.Organizations;

public class UpdateAssistanceRequestStatusRequestValidator : AbstractValidator<UpdateAssistanceRequestStatusRequest>
{
    public UpdateAssistanceRequestStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(status => status is MedicineAssistanceRequestStatuses.UnderReview or MedicineAssistanceRequestStatuses.Fulfilled or MedicineAssistanceRequestStatuses.Rejected)
            .WithMessage("Only UnderReview, Fulfilled, or Rejected are valid organization statuses.");
        RuleFor(x => x.ResponseNote).MaximumLength(1000);
    }
}
