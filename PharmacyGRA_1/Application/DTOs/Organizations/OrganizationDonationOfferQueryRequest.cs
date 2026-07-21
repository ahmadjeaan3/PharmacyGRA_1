namespace PharmacyProjectGRA.Application.DTOs.Organizations;

public class OrganizationDonationOfferQueryRequest
{
    public string? Status { get; set; }
    public Guid? CampaignId { get; set; }
    public int Take { get; set; } = 50;
}
