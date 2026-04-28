namespace PharmacyProjectGRA.Application.DTOs.Admin;

public class AdminDashboardRecentMedicineRequestDto
{
    public Guid RequestId { get; set; }
    public string RequestCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string StatusDisplayText { get; set; } = string.Empty;
    public string MedicineName { get; set; } = string.Empty;
    public string PharmacyName { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? StatusUpdatedAtUtc { get; set; }
}
