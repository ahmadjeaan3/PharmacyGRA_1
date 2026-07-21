namespace PharmacyProjectGRA.Application.DTOs.Organizations;

public class OrganizationSummaryDto
{
    public Guid OrganizationId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsApproved { get; set; }
    public int ActiveCampaignsCount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
