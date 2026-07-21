namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserProfileDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; }
    public bool HasSavedLocation { get; set; }
    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }
    public double? CurrentLocationAccuracyMeters { get; set; }
    public string CurrentLocationSource { get; set; } = string.Empty;
    public DateTime? LastLocationUpdatedAtUtc { get; set; }
    public bool HasMedicalProfile { get; set; }
    public bool HasEmergencyContact { get; set; }
    public int SearchHistoryCount { get; set; }
    public int RatingsCount { get; set; }
}
