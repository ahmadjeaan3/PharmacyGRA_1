namespace PharmacyProjectGRA.Application.DTOs.Admin;

public class ReviewOrganizationVerificationRequest
{
    public string VerificationStatus { get; set; } = string.Empty;
    public string? VerificationNotes { get; set; }
}
