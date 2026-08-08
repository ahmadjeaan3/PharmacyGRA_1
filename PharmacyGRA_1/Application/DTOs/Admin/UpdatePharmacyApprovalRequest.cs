namespace PharmacyProjectGRA.Application.DTOs.Admin;

public class UpdatePharmacyApprovalRequest
{
    public bool IsApproved { get; set; }
    public bool IsManualDecision { get; set; }
    public string? Reason { get; set; }
}
