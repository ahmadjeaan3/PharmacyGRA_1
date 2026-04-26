using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class UpdatePharmacyRequestStatusRequestValidator : AbstractValidator<UpdatePharmacyRequestStatusRequest>
{
    public UpdatePharmacyRequestStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(MedicineRequestStatuses.All.Contains)
            .WithMessage("Invalid request status.");
        RuleFor(x => x.PharmacyResponseNote).MaximumLength(1000);
    }
}
