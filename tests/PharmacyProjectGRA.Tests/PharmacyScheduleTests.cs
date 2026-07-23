using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Application.Validators.Pharmacies;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Services;

namespace PharmacyProjectGRA.Tests;

public sealed class PharmacyScheduleTests
{
    [Fact]
    public void WorkingPeriodValidator_AcceptsPeriodThatEndsNextDay()
    {
        var request = new PharmacyWorkingPeriodRequest
        {
            DayOfWeek = DayOfWeek.Monday,
            OpenTime = new TimeSpan(22, 0, 0),
            CloseTime = new TimeSpan(6, 0, 0)
        };

        var result = new PharmacyWorkingPeriodRequestValidator().Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void WorkingHoursValidator_RejectsOverlapWithPreviousOvernightPeriod()
    {
        var request = new UpdatePharmacyWorkingHoursRequest
        {
            Periods =
            [
                new() { DayOfWeek = DayOfWeek.Monday, OpenTime = new TimeSpan(22, 0, 0), CloseTime = new TimeSpan(6, 0, 0) },
                new() { DayOfWeek = DayOfWeek.Tuesday, OpenTime = new TimeSpan(5, 0, 0), CloseTime = new TimeSpan(12, 0, 0) }
            ]
        };

        var result = new UpdatePharmacyWorkingHoursRequestValidator().Validate(request);

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("2026-07-20T20:00:00+00:00", true)]
    [InlineData("2026-07-21T02:00:00+00:00", true)]
    [InlineData("2026-07-21T04:00:00+00:00", false)]
    public void EvaluateOpenStatus_HandlesBothSidesOfMidnight(string utcTimestamp, bool expected)
    {
        var pharmacy = new PharmacyProfile
        {
            TimeZoneId = "UTC",
            WorkingHours =
            [
                new WorkingHour
                {
                    DayOfWeek = DayOfWeek.Monday,
                    OpenTime = new TimeSpan(19, 0, 0),
                    CloseTime = new TimeSpan(3, 0, 0)
                }
            ]
        };

        var status = PharmacyScheduleHelper.EvaluateOpenStatus(pharmacy, DateTimeOffset.Parse(utcTimestamp));

        Assert.Equal(expected, status.IsOpenNow);
    }
}
