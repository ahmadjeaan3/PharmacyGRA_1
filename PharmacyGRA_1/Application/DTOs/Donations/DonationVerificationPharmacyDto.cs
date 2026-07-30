namespace PharmacyProjectGRA.Application.DTOs.Donations;

public class DonationVerificationPharmacyDto
{
    public Guid PharmacyId { get; set; }
    public string PharmacyName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double? DistanceMeters { get; set; }
}
