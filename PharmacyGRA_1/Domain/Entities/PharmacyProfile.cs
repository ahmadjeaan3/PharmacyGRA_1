using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class PharmacyProfile : BaseEntity
{
    public Guid AppUserId { get; set; }
    public string PharmacyName { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsApproved { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? ExternalPlaceId { get; set; }
    public DateTime? LocationSyncedAtUtc { get; set; }
    public string TimeZoneId { get; set; } = "Syria Standard Time";
    public string LocationSource { get; set; } = "Unknown";
    public bool IsLocationVerified { get; set; }
    public double? LocationAccuracyMeters { get; set; }
    public DateTime? LocationVerifiedAtUtc { get; set; }
    public bool HasDeliveryService { get; set; }

    public AppUser AppUser { get; set; } = null!;
    public ICollection<InventoryItem> InventoryItems { get; set; } = [];
    public ICollection<WorkingHour> WorkingHours { get; set; } = [];
    public ICollection<Rating> Ratings { get; set; } = [];
    public ICollection<MedicineRequest> MedicineRequests { get; set; } = [];
    public ICollection<MedicineDonationOffer> ReviewedDonationOffers { get; set; } = [];
    public ICollection<PharmacyLicenseVerification> LicenseVerifications { get; set; } = [];
}
