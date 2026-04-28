using PharmacyProjectGRA.Application.DTOs.Organizations;

namespace PharmacyProjectGRA.Application.DTOs.Admin;

public class AdminOrganizationVerificationDto
{
    public Guid OrganizationId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public Guid OwnerUserId { get; set; }
    public string OwnerFullName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string RegistrationNumber { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public string VerificationStatus { get; set; } = string.Empty;
    public string? VerificationNotes { get; set; }
    public DateTime? VerificationSubmittedAtUtc { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public IReadOnlyList<OrganizationVerificationDocumentDto> Documents { get; set; } = [];
}
