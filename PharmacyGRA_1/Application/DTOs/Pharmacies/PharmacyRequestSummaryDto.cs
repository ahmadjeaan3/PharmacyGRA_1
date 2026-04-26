namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyRequestSummaryDto
{
    public Guid RequestId { get; set; }
    public Guid PharmacyId { get; set; }
    public Guid UserId { get; set; }
    public Guid MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public string? UserPhoneNumber { get; set; }
    public int RequestedQuantity { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? StatusUpdatedAtUtc { get; set; }
}
