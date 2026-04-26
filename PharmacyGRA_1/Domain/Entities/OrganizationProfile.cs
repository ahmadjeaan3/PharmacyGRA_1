using PharmacyProjectGRA.Domain.Common;
namespace PharmacyProjectGRA.Domain.Entities;
public class OrganizationProfile : BaseEntity
{
    public Guid AppUserId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsApproved { get; set; }
    public AppUser AppUser { get; set; } = null!;
    public ICollection<DonationCampaign> DonationCampaigns { get; set; } = [];
    public ICollection<MedicineDonationOffer> TargetDonationOffers { get; set; } = [];
    public ICollection<MedicineAssistanceRequest> TargetAssistanceRequests { get; set; } = [];
}
