namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class UpdatePharmacyLocationRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? AccuracyMeters { get; set; }
    public string? City { get; set; }
    public string? Area { get; set; }
    public string? Address { get; set; }
    public string? TimeZoneId { get; set; }
    public bool TryVerifyWithGoogle { get; set; } = true;
    public bool OverwriteNameFromGoogle { get; set; }
    public bool OverwriteAddressFromGoogle { get; set; } = true;
}
