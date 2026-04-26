namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserHealthCardDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? BloodType { get; set; }
    public IReadOnlyList<string> Allergies { get; set; } = [];
    public IReadOnlyList<string> ChronicConditions { get; set; } = [];
    public IReadOnlyList<string> CurrentMedications { get; set; } = [];
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhoneNumber { get; set; }
    public string? EmergencyNotes { get; set; }
    public DateTime? LastUpdatedAtUtc { get; set; }
}
