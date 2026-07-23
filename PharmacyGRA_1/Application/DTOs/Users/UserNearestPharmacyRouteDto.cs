using PharmacyProjectGRA.Application.DTOs.Locations;

namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserNearestPharmacyRouteDto
{
    public double OriginLatitude { get; set; }
    public double OriginLongitude { get; set; }
    public UserNearbyPharmacyMapItemDto Pharmacy { get; set; } = new();
    public bool RouteAvailable { get; set; }
    public double DistanceMeters { get; set; }
    public double? DurationSeconds { get; set; }
    public IReadOnlyList<RouteCoordinateDto> Path { get; set; } = [];
    public string DirectionsUrl { get; set; } = string.Empty;
}
