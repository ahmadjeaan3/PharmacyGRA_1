using PharmacyProjectGRA.Application.DTOs.Medicines;

namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyRequestSummaryDto
{
    public Guid RequestId { get; set; }
    public string RequestCode { get; set; } = string.Empty;
    public Guid PharmacyId { get; set; }
    public Guid UserId { get; set; }
    public Guid MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string? ArabicMedicineName { get; set; }
    public string MedicineDisplayName { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public string? UserPhoneNumber { get; set; }
    public int RequestedQuantity { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StatusDisplayText { get; set; } = string.Empty;
    public string? Note { get; set; }
    public string? PharmacyResponseNote { get; set; }
    public MedicineAlternativeSuggestionDto? SuggestedAlternative { get; set; }
    public bool CanRespond { get; set; }
    public bool HasPharmacyResponse { get; set; }
    public bool IsFinalStatus { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? StatusUpdatedAtUtc { get; set; }
    public DateTime? RespondedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
}
