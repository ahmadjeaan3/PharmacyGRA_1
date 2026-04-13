using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class UpdatePharmacyWorkingHoursRequestValidator : AbstractValidator<UpdatePharmacyWorkingHoursRequest>
{
    public UpdatePharmacyWorkingHoursRequestValidator()
    {
        RuleFor(x => x.Periods).NotNull();
        RuleForEach(x => x.Periods).SetValidator(new PharmacyWorkingPeriodRequestValidator());
        RuleFor(x => x.Periods)
            .Must(HaveNoOverlaps)
            .WithMessage("Working periods for the same day must not overlap.");
    }

    private static bool HaveNoOverlaps(IReadOnlyList<PharmacyWorkingPeriodRequest>? periods)
    {
        if (periods is null || periods.Count == 0)
        {
            return true;
        }

        foreach (var dayGroup in periods.Where(x => !x.IsClosed).GroupBy(x => x.DayOfWeek))
        {
            var ordered = dayGroup
                .Where(x => x.OpenTime.HasValue && x.CloseTime.HasValue)
                .OrderBy(x => x.OpenTime)
                .ToList();

            for (var i = 1; i < ordered.Count; i++)
            {
                if (ordered[i - 1].CloseTime > ordered[i].OpenTime)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
