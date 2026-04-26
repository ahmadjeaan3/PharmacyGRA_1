using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Domain.Entities;

public class MedicineAssistanceRequest : BaseEntity
{
    public Guid RequestedByUserId { get; set; }
    public Guid MedicineId { get; set; }
    public Guid? TargetOrganizationProfileId { get; set; }
    public Guid? DonationCampaignId { get; set; }
    public int RequestedPackageCount { get; set; }
    public DateTime? NeededBeforeUtc { get; set; }
    public string Status { get; set; } = MedicineAssistanceRequestStatuses.Open;
    public string? Notes { get; set; }
    public string? ResponseNote { get; set; }
    public DateTime? StatusUpdatedAtUtc { get; set; }
    public DateTime? FulfilledAtUtc { get; set; }

    public AppUser RequestedByUser { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
    public OrganizationProfile? TargetOrganizationProfile { get; set; }
    public DonationCampaign? DonationCampaign { get; set; }
}
