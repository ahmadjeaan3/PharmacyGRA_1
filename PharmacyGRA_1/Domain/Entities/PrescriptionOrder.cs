using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Domain.Entities;

public class PrescriptionOrder : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? PharmacyProfileId { get; set; }
    public string Status { get; set; } = PrescriptionOrderStatuses.Analyzed;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string FileHash { get; set; } = string.Empty;
    public string WarningsSerialized { get; set; } = "[]";
    public decimal MatchPercentage { get; set; }
    public DateTime? ReservedUntilUtc { get; set; }
    public string? PickupCode { get; set; }
    public DateTime? CollectedAtUtc { get; set; }
    public bool DoseRemindersEnabled { get; set; }
    public bool RefillReminderEnabled { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }

    public AppUser User { get; set; } = null!;
    public PharmacyProfile? PharmacyProfile { get; set; }
    public ICollection<PrescriptionOrderItem> Items { get; set; } = [];
    public ICollection<MedicationReminder> Reminders { get; set; } = [];
}
