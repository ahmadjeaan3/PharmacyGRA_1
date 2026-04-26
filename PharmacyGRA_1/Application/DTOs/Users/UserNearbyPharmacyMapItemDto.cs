namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserNearbyPharmacyMapItemDto
{
    public string MarkerId { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public Guid? PharmacyId { get; set; }
    public string? ExternalPlaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double DistanceMeters { get; set; }
    public bool IsOpenNow { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public double AverageRating { get; set; }
    public int RatingsCount { get; set; }
    public bool HasDeliveryService { get; set; }
    public bool IsLocationVerified { get; set; }
    public string? GoogleMapsUrl { get; set; }
}
