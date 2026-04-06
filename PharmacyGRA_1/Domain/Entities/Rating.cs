using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class Rating : BaseEntity
{
    public Guid PharmacyProfileId { get; set; }
    public Guid UserId { get; set; }
    public int Score { get; set; }
    public string? Comment { get; set; }

    public PharmacyProfile PharmacyProfile { get; set; } = null!;
    public AppUser User { get; set; } = null!;
}
