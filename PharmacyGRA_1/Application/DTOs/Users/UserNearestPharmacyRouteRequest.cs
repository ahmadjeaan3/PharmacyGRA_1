namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserNearestPharmacyRouteRequest
{
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int RadiusInMeters { get; set; } = 5000;
}
