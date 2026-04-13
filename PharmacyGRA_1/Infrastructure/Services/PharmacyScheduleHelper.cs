using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Infrastructure.Services;

public static class PharmacyScheduleHelper
{
    public static PharmacyStatusInfo EvaluateOpenStatus(PharmacyProfile pharmacy, DateTimeOffset utcNow)
    {
        var timeZone = ResolveTimeZone(pharmacy.TimeZoneId);
        var localNow = TimeZoneInfo.ConvertTime(utcNow, timeZone);
        var currentTime = localNow.TimeOfDay;
        var periods = pharmacy.WorkingHours
            .Where(x => x.DayOfWeek == localNow.DayOfWeek && !x.IsClosed && x.OpenTime.HasValue && x.CloseTime.HasValue)
            .OrderBy(x => x.OpenTime)
            .ToList();

        if (periods.Count == 0)
        {
            return new PharmacyStatusInfo(false, "No working hours", localNow.DateTime, timeZone.Id);
        }

        var isOpenNow = periods.Any(x => x.OpenTime <= currentTime && currentTime < x.CloseTime);
        return new PharmacyStatusInfo(
            isOpenNow,
            isOpenNow ? "Open now" : "Closed now",
            localNow.DateTime,
            timeZone.Id);
    }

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
