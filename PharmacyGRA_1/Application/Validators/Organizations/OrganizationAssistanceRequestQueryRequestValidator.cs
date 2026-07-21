using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Organizations;
using PharmacyProjectGRA.Domain.Constants;
namespace PharmacyProjectGRA.Application.Validators.Organizations;

public class OrganizationAssistanceRequestQueryRequestValidator : AbstractValidator<OrganizationAssistanceRequestQueryRequest>
{
    public OrganizationAssistanceRequestQueryRequestValidator()
    {
        RuleFor(x => x.Take).InclusiveBetween(1, 100);
        RuleFor(x => x.Status)
            .Must(status => string.IsNullOrWhiteSpace(status) || MedicineAssistanceRequestStatuses.All.Contains(status))
            .WithMessage("Assistance request status is invalid.");
    }
}
