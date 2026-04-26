using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class UserMedicalProfile : BaseEntity
{
    public Guid UserId { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? BloodType { get; set; }
    public string? AllergiesSerialized { get; set; }
    public string? ChronicConditionsSerialized { get; set; }
    public string? CurrentMedicationsSerialized { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhoneNumber { get; set; }
    public string? EmergencyNotes { get; set; }
    public DateTime? LastUpdatedAtUtc { get; set; }

    public AppUser User { get; set; } = null!;
}
