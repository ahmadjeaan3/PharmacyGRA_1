using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class PharmacyWorkingPeriodRequestValidator : AbstractValidator<PharmacyWorkingPeriodRequest>
{
    public PharmacyWorkingPeriodRequestValidator()
    {
        RuleFor(x => x.DayOfWeek).IsInEnum();

        RuleFor(x => x.OpenTime)
            .NotNull()
            .When(x => !x.IsClosed);

        RuleFor(x => x.CloseTime)
            .NotNull()
            .When(x => !x.IsClosed);

        RuleFor(x => x)
            .Must(x => x.IsClosed || (x.OpenTime.HasValue && x.CloseTime.HasValue && x.OpenTime != x.CloseTime))
            .WithMessage("Open time and close time must be different for active working periods.");
    }
}
