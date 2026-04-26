using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Donations;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Donations;

public class MedicineAssistanceRequestQueryRequestValidator : AbstractValidator<MedicineAssistanceRequestQueryRequest>
{
    public MedicineAssistanceRequestQueryRequestValidator()
    {
        RuleFor(x => x.Take).InclusiveBetween(1, 100);

        RuleFor(x => x.Status)
            .Must(status => string.IsNullOrWhiteSpace(status) || MedicineAssistanceRequestStatuses.All.Contains(status))
            .WithMessage("Assistance request status is invalid.");
    }
}
