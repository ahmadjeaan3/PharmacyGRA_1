namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyWorkingPeriodRequest
{
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan? OpenTime { get; set; }
    public TimeSpan? CloseTime { get; set; }
    public bool IsClosed { get; set; }
}
