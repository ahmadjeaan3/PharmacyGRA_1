using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class HomePageVisitor : BaseEntity
{
    public string VisitorHash { get; set; } = string.Empty;
    public DateTime LastVisitedAtUtc { get; set; } = DateTime.UtcNow;
    public long VisitCount { get; set; } = 1;
}
