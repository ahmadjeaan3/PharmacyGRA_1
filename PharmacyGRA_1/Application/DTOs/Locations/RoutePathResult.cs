namespace PharmacyProjectGRA.Application.DTOs.Locations;

public class RoutePathResult
{
    public double DistanceMeters { get; set; }
    public double DurationSeconds { get; set; }
    public IReadOnlyList<RouteCoordinateDto> Coordinates { get; set; } = [];
}

public class RouteCoordinateDto
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}
