namespace PharmacyProjectGRA.Application.DTOs.Organizations;

public class OrganizationAssistanceRequestQueryRequest
{
    public string? Status { get; set; }
    public Guid? CampaignId { get; set; }
    public int Take { get; set; } = 50;
}
