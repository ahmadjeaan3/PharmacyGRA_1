namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

/// <summary>
/// The minimum clinically relevant profile shared with the pharmacy for one
/// medicine request. Emergency-contact data is intentionally excluded.
/// </summary>
public sealed class SharedPatientMedicalProfileDto
{
    public bool HasMedicalProfile { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public int? Age { get; set; }
    public string? BloodType { get; set; }
    public IReadOnlyList<string> Allergies { get; set; } = [];
    public IReadOnlyList<string> ChronicConditions { get; set; } = [];
    public IReadOnlyList<string> CurrentMedications { get; set; } = [];
    public DateTime? LastUpdatedAtUtc { get; set; }
}
