namespace PharmacyProjectGRA.Application.DTOs.Organizations;

public class UpdateAssistanceRequestStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? ResponseNote { get; set; }
}
