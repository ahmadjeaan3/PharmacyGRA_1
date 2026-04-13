namespace PharmacyProjectGRA.Application.DTOs.Locations;

public class PharmacyLocationSearchRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int Radius { get; set; } = 2000;
    public string Type { get; set; } = "pharmacy";
    public string? Keyword { get; set; }
    public bool OpenNow { get; set; }
    public int MaxResults { get; set; } = 20;
}
