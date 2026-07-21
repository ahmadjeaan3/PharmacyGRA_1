using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Constants;
namespace PharmacyProjectGRA.Domain.Entities;

public class MedicineDonationOffer : BaseEntity
{
    public Guid DonorUserId { get; set; }
    public Guid MedicineId { get; set; }
    public Guid? TargetOrganizationProfileId { get; set; }
    public Guid? DonationCampaignId { get; set; }
    public int PackageCount { get; set; }
    public DateTime? ExpiryDateUtc { get; set; }
    public bool IsSealed { get; set; }
    public string Status { get; set; } = DonationOfferStatuses.PendingReview;
    public string? Notes { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime? ReceivedAtUtc { get; set; }
    public AppUser DonorUser { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
    public OrganizationProfile? TargetOrganizationProfile { get; set; }
    public DonationCampaign? DonationCampaign { get; set; }
}
