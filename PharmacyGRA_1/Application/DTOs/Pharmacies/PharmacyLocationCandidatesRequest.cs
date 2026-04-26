namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyLocationCandidatesRequest
{
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int RadiusInMeters { get; set; } = 250;
    public int Take { get; set; } = 5;
}
