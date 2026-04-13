using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class SearchHistory : BaseEntity
{
    public Guid UserId { get; set; }
    public string SearchType { get; set; } = string.Empty;
    public string Query { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int? RadiusInMeters { get; set; }
    public int ResultCount { get; set; }
    public DateTime SearchedAtUtc { get; set; } = DateTime.UtcNow;

    public AppUser User { get; set; } = null!;
}
