using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class WorkingHour : BaseEntity
{
    public Guid PharmacyProfileId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan? OpenTime { get; set; }
    public TimeSpan? CloseTime { get; set; }
    public bool IsClosed { get; set; }

    public PharmacyProfile PharmacyProfile { get; set; } = null!;
}
