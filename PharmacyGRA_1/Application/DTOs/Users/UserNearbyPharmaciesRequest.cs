namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserNearbyPharmaciesRequest
{
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int RadiusInMeters { get; set; } = 5000;
    public int Take { get; set; } = 3;
}
