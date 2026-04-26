using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class PharmacyRequestQueryRequestValidator : AbstractValidator<PharmacyRequestQueryRequest>
{
    public PharmacyRequestQueryRequestValidator()
    {
        RuleFor(x => x.Take).InclusiveBetween(1, 100);
        RuleFor(x => x.Status)
            .Must(x => string.IsNullOrWhiteSpace(x) || MedicineRequestStatuses.All.Contains(x))
            .WithMessage("Invalid request status.");
        RuleFor(x => x.SearchTerm).MaximumLength(200);
    }
}
