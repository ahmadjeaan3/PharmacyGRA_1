namespace PharmacyProjectGRA.Application.DTOs.Admin;

public class AdminAccountSummaryDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Role { get; set; } = string.Empty;
    public string? ProfileName { get; set; }
    public string? City { get; set; }
    public bool IsActive { get; set; }
    public bool? IsApproved { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class AdminAccountDetailsDto : AdminAccountSummaryDto
{
    public string? Area { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }
    public string? LicenseOrRegistrationNumber { get; set; }
    public string? VerificationStatus { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTime? LastLocationUpdatedAtUtc { get; set; }
    public int InventoryItemsCount { get; set; }
    public int MedicineRequestsCount { get; set; }
    public int CampaignsCount { get; set; }
    public int DonationOffersCount { get; set; }
    public int AssistanceRequestsCount { get; set; }
    public int SearchHistoryCount { get; set; }
    public int NotificationsCount { get; set; }
    public string? BloodType { get; set; }
    public string? Allergies { get; set; }
    public string? ChronicConditions { get; set; }
    public string? CurrentMedications { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhoneNumber { get; set; }
}

public class UpdateAdminAccountStatusRequest
{
    public bool IsActive { get; set; }
    public string? Reason { get; set; }
}
