namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserLocationUpdateRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? AccuracyMeters { get; set; }
    public string? Source { get; set; }
}
