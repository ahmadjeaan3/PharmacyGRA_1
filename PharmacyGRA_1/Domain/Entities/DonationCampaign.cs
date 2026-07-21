using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Constants;
namespace PharmacyProjectGRA.Domain.Entities;

public class DonationCampaign : BaseEntity
{
    public Guid OrganizationProfileId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? RequestedMedicinesSummary { get; set; }
    public string? City { get; set; }
    public string? Area { get; set; }
    public bool IsUrgent { get; set; }
    public bool AcceptsPublicDonations { get; set; } = true;
    public string Status { get; set; } = DonationCampaignStatuses.Draft;
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public OrganizationProfile OrganizationProfile { get; set; } = null!;
    public ICollection<MedicineDonationOffer> DonationOffers { get; set; } = [];
    public ICollection<MedicineAssistanceRequest> AssistanceRequests { get; set; } = [];
}
