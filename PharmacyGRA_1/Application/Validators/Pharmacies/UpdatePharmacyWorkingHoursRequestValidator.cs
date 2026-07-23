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
        RuleFor(x => x.Periods)
            .Must(HaveConsistentDayDefinitions)
            .WithMessage("A day cannot contain both a closed entry and working periods.");
    }

    private static bool HaveNoOverlaps(IReadOnlyList<PharmacyWorkingPeriodRequest>? periods)
    {
        if (periods is null || periods.Count == 0)
        {
            return true;
        }

        const double minutesPerDay = 24 * 60;
        const double minutesPerWeek = 7 * minutesPerDay;
        var intervals = periods
            .Where(x => !x.IsClosed && x.OpenTime.HasValue && x.CloseTime.HasValue && x.OpenTime != x.CloseTime)
            .Select(x =>
            {
                var start = ((int)x.DayOfWeek * minutesPerDay) + x.OpenTime!.Value.TotalMinutes;
                var end = ((int)x.DayOfWeek * minutesPerDay) + x.CloseTime!.Value.TotalMinutes;
                if (end <= start)
                {
                    end += minutesPerDay;
                }

                return (Start: start, End: end);
            })
            .ToList();

        for (var i = 0; i < intervals.Count; i++)
        {
            for (var j = i + 1; j < intervals.Count; j++)
            {
                foreach (var weekOffset in new[] { -minutesPerWeek, 0d, minutesPerWeek })
                {
                    var shiftedStart = intervals[j].Start + weekOffset;
                    var shiftedEnd = intervals[j].End + weekOffset;
                    if (intervals[i].Start < shiftedEnd && shiftedStart < intervals[i].End)
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    private static bool HaveConsistentDayDefinitions(IReadOnlyList<PharmacyWorkingPeriodRequest>? periods)
    {
        if (periods is null)
        {
            return true;
        }

        return periods
            .GroupBy(x => x.DayOfWeek)
            .All(day => !day.Any(x => x.IsClosed) || day.Count() == 1);
    }
}
