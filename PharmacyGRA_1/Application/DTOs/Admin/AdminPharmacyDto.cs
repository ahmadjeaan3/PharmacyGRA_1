namespace PharmacyProjectGRA.Application.DTOs.Admin;

public class AdminPharmacyDto
{
    public Guid PharmacyId { get; set; }
    public Guid OwnerUserId { get; set; }
    public string PharmacyName { get; set; } = string.Empty;
    public string OwnerFullName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public string? LicenseVerificationStatus { get; set; }
    public double? LicenseVerificationMatchScore { get; set; }
    public bool? IsLicenseNameMatch { get; set; }
    public DateTime? LicenseVerificationSubmittedAtUtc { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
