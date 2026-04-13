namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class UpdatePharmacyLocationRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? City { get; set; }
    public string? Area { get; set; }
    public string? Address { get; set; }
    public string? TimeZoneId { get; set; }
}
