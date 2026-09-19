using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Domain.Entities;

public class SosAlert : BaseEntity
{
    public Guid? UserId { get; set; }
    public AppUser? User { get; set; }
    public string? GuestFullName { get; set; }
    public string? GuestPhoneNumber { get; set; }
    public string? GuestArea { get; set; }
    public string? PublicReferenceCode { get; set; }
    public string? PublicAccessTokenHash { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? AccuracyMeters { get; set; }
    public string Status { get; set; } = UrgentMedicineRequestStatuses.New;
    public DateTime? UpdatedAtUtc { get; set; }
    public Guid? HandledByUserId { get; set; }
    public string? HandledByName { get; set; }
    public string? ResolutionNote { get; set; }
    public ICollection<SosAlertRecipient> Recipients { get; set; } = [];
}

public class SosAlertRecipient : BaseEntity
{
    public Guid SosAlertId { get; set; }
    public SosAlert SosAlert { get; set; } = null!;
    public Guid RecipientUserId { get; set; }
}
