using PharmacyProjectGRA.Application.DTOs.Medicines;

namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyRequestDetailsDto : PharmacyRequestSummaryDto
{
    public string PharmacyName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string? RequestedMedicineScientificName { get; set; }
    public string? RequestedMedicineArabicScientificName { get; set; }
    public string? RequestedMedicineComposition { get; set; }
    public string? RequestedMedicineDosageForm { get; set; }
    public string? RequestedMedicineCapacity { get; set; }
    public bool IsRequestedMedicineCurrentlyAvailable { get; set; }
    public bool MedicalProfileAccessGranted { get; set; }
    public DateTime? MedicalProfileSharedAtUtc { get; set; }
    public SharedPatientMedicalProfileDto? SharedMedicalProfile { get; set; }
    public IReadOnlyList<MedicineAlternativeSuggestionDto> AlternativeCandidates { get; set; } = [];
}
