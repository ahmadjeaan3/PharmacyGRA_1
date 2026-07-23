using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Medicines;

namespace PharmacyProjectGRA.Application.Validators.Medicines;

public class MedicineQueryRequestValidator : AbstractValidator<MedicineQueryRequest>
{
    public MedicineQueryRequestValidator()
    {
        RuleFor(x => x.SearchTerm).MaximumLength(200);
        RuleFor(x => x.PageNumber).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
