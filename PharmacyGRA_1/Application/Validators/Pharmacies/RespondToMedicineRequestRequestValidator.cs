using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class RespondToMedicineRequestRequestValidator : AbstractValidator<RespondToMedicineRequestRequest>
{
    public RespondToMedicineRequestRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(MedicineRequestWorkflow.IsPharmacyResponseSupported)
            .WithMessage("Invalid pharmacy response status.");

        RuleFor(x => x.PharmacyResponseNote)
            .MaximumLength(1000);

        RuleFor(x => x.SuggestedAlternativeMedicineId)
            .Null()
            .When(x => MedicineRequestWorkflow.NormalizePharmacyResponse(x.Status) == MedicineRequestStatuses.Available)
            .WithMessage("Alternative suggestion can only be sent when the requested medicine is unavailable.");
    }
}
