namespace PharmacyProjectGRA.Application.DTOs.Admin;

public class AdminDashboardRequestStatusCountDto
{
    public string Status { get; set; } = string.Empty;
    public string StatusDisplayText { get; set; } = string.Empty;
    public int Count { get; set; }
}
