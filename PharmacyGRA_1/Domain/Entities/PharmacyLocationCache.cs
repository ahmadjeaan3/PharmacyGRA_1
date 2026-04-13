using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class PharmacyLocationCache : BaseEntity
{
    public string PlaceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double Rating { get; set; }
    public int TotalRatings { get; set; }
    public bool IsOpenNow { get; set; }
    public string? TypesJson { get; set; }
    public string? PhotoUrl { get; set; }
    public string? GoogleMapsUrl { get; set; }
    public DateTime LastUpdatedUtc { get; set; } = DateTime.UtcNow;
}
