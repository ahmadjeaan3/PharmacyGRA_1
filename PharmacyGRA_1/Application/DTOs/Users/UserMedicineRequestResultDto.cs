using PharmacyProjectGRA.Application.DTOs.Medicines;

namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserMedicineRequestResultDto
{
    public Guid RequestId { get; set; }
    public string RequestCode { get; set; } = string.Empty;
    public Guid PharmacyId { get; set; }
    public Guid MedicineId { get; set; }
    public string PharmacyName { get; set; } = string.Empty;
    public string MedicineName { get; set; } = string.Empty;
    public string? ArabicMedicineName { get; set; }
    public string MedicineDisplayName { get; set; } = string.Empty;
    public int RequestedQuantity { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StatusDisplayText { get; set; } = string.Empty;
    public string? Note { get; set; }
    public MedicineAlternativeSuggestionDto? SuggestedAlternative { get; set; }
    public bool CanCancel { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
