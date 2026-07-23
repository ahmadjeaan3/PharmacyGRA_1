using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Infrastructure.Services;

public static class PharmacyScheduleHelper
{
    public static PharmacyStatusInfo EvaluateOpenStatus(PharmacyProfile pharmacy, DateTimeOffset utcNow)
    {
        var timeZone = ResolveTimeZone(pharmacy.TimeZoneId);
        var localNow = TimeZoneInfo.ConvertTime(utcNow, timeZone);
        var currentTime = localNow.TimeOfDay;
        var previousDay = PreviousDay(localNow.DayOfWeek);
        var relevantPeriods = pharmacy.WorkingHours
            .Where(x => !x.IsClosed && x.OpenTime.HasValue && x.CloseTime.HasValue)
            .Where(x => x.DayOfWeek == localNow.DayOfWeek || (x.DayOfWeek == previousDay && IsOvernight(x)))
            .ToList();

        if (relevantPeriods.Count == 0)
        {
            return new PharmacyStatusInfo(false, "No working hours", localNow.DateTime, timeZone.Id);
        }

        var isOpenNow = relevantPeriods.Any(x => IsOpenAt(x, localNow.DayOfWeek, currentTime));
        return new PharmacyStatusInfo(
            isOpenNow,
            isOpenNow ? "Open now" : "Closed now",
            localNow.DateTime,
            timeZone.Id);
    }

    private static bool IsOpenAt(WorkingHour period, DayOfWeek currentDay, TimeSpan currentTime)
    {
        var openTime = period.OpenTime!.Value;
        var closeTime = period.CloseTime!.Value;

        if (openTime < closeTime)
        {
            return period.DayOfWeek == currentDay && openTime <= currentTime && currentTime < closeTime;
        }

        return period.DayOfWeek == currentDay
            ? currentTime >= openTime
            : currentTime < closeTime;
    }

    private static bool IsOvernight(WorkingHour period) =>
        period.OpenTime!.Value > period.CloseTime!.Value;

    private static DayOfWeek PreviousDay(DayOfWeek day) =>
        (DayOfWeek)(((int)day + 6) % 7);

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        var normalized = string.IsNullOrWhiteSpace(timeZoneId) ? "Syria Standard Time" : timeZoneId.Trim();

        var candidates = new[]
        {
            normalized,
            normalized switch
            {
                "Asia/Damascus" => "Syria Standard Time",
                "Asia/Riyadh" => "Arab Standard Time",
                _ => normalized
            }
        }.Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var candidate in candidates)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(candidate);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.Local;
    }

    public sealed record PharmacyStatusInfo(bool IsOpenNow, string StatusText, DateTime LocalDateTime, string TimeZoneId);
}
