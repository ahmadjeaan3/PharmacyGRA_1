namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserMedicineRequestSummaryDto
{
    public Guid RequestId { get; set; }
    public Guid PharmacyId { get; set; }
    public Guid MedicineId { get; set; }
    public string PharmacyName { get; set; } = string.Empty;
    public string MedicineName { get; set; } = string.Empty;
    public int RequestedQuantity { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
    public string? PharmacyResponseNote { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? StatusUpdatedAtUtc { get; set; }
    public DateTime? RespondedAtUtc { get; set; }
    public DateTime? FulfilledAtUtc { get; set; }
    public string? PharmacyPhoneNumber { get; set; }
    public bool PharmacyIsOpenNow { get; set; }
    public string PharmacyStatusText { get; set; } = string.Empty;
}
