using Microsoft.AspNetCore.Identity;
using PharmacyProjectGRA.Domain.Constants;
namespace PharmacyProjectGRA.Domain.Entities;

public class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public byte[]? ProfileImageData { get; set; }
    public string? ProfileImageContentType { get; set; }
    public DateTime? ProfileImageUpdatedAtUtc { get; set; }
    public double? CurrentLatitude { get; set; }
    public double? CurrentLongitude { get; set; }
    public double? CurrentLocationAccuracyMeters { get; set; }
    public string CurrentLocationSource { get; set; } = UserLocationSources.Unknown;
    public DateTime? LastLocationUpdatedAtUtc { get; set; }
    public PharmacyProfile? PharmacyProfile { get; set; }
    public OrganizationProfile? OrganizationProfile { get; set; }
    public WarehouseProfile? WarehouseProfile { get; set; }
    public WarehouseRepresentativeProfile? RepresentativeProfile { get; set; }
    public UserMedicalProfile? MedicalProfile { get; set; }
    public ICollection<SearchHistory> SearchHistories { get; set; } = [];
    public ICollection<Rating> Ratings { get; set; } = [];
    public ICollection<ChatSession> ChatSessions { get; set; } = [];
    public ICollection<MedicineRequest> MedicineRequests { get; set; } = [];
    public ICollection<Notification> Notifications { get; set; } = [];
    public ICollection<MedicineDonationOffer> DonationOffers { get; set; } = [];
    public ICollection<MedicineAssistanceRequest> AssistanceRequests { get; set; } = [];
}
