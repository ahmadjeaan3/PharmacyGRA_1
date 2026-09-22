namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserMedicineRequestDetailsDto : UserMedicineRequestSummaryDto
{
    public string PharmacyCity { get; set; } = string.Empty;
    public string PharmacyArea { get; set; } = string.Empty;
    public string PharmacyAddress { get; set; } = string.Empty;
    public double? PharmacyLatitude { get; set; }
    public double? PharmacyLongitude { get; set; }
    public string? PharmacyGoogleMapsUrl { get; set; }
    public bool IsRequestedMedicineCurrentlyAvailable { get; set; }
    public bool ShareMedicalProfileWithPharmacy { get; set; }
}
