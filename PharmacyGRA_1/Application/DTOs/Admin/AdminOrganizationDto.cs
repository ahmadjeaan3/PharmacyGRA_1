namespace PharmacyProjectGRA.Application.DTOs.Admin;

public class AdminOrganizationDto
{
    public Guid OrganizationId { get; set; }
    public Guid OwnerUserId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public string OwnerFullName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string RegistrationNumber { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public string VerificationStatus { get; set; } = string.Empty;
    public int VerificationDocumentsCount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
