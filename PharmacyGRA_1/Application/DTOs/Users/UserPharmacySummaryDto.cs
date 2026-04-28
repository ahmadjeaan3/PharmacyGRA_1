namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserPharmacySummaryDto
{
    public Guid PharmacyId { get; set; }
    public string PharmacyName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Description { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? ExternalPlaceId { get; set; }
    public string? LocationGoogleMapsUrl { get; set; }
    public double DistanceMeters { get; set; }
    public double AverageRating { get; set; }
    public int RatingsCount { get; set; }
    public bool HasDeliveryService { get; set; }
    public bool IsLocationVerified { get; set; }
    public bool IsApproved { get; set; }
    public bool IsOpenNow { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public double RankingScore { get; set; }
}
