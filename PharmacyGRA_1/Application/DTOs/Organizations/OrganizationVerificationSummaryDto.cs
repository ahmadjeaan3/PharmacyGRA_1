namespace PharmacyProjectGRA.Application.DTOs.Organizations;

public class OrganizationVerificationSummaryDto
{
    public Guid OrganizationId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public string VerificationStatus { get; set; } = string.Empty;
    public string? VerificationNotes { get; set; }
    public DateTime? VerificationSubmittedAtUtc { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public IReadOnlyList<OrganizationVerificationDocumentDto> Documents { get; set; } = [];
}
