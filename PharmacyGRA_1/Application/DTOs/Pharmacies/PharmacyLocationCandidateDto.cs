namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyLocationCandidateDto
{
    public string PlaceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double DistanceMeters { get; set; }
    public double Rating { get; set; }
    public int TotalRatings { get; set; }
    public bool IsOpenNow { get; set; }
    public string? PhotoUrl { get; set; }
    public string GoogleMapsUrl { get; set; } = string.Empty;
    public bool IsBestMatch { get; set; }
}
