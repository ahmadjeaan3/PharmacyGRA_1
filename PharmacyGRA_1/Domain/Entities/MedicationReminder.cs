using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class MedicationReminder : BaseEntity
{
    public Guid PrescriptionOrderId { get; set; }
    public Guid UserId { get; set; }
    public Guid? MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string? DosageInstructions { get; set; }
    public TimeOnly ReminderTime { get; set; } = new(9, 0);
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public DateTime? RefillDueAtUtc { get; set; }
    public DateTime? LastDoseReminderAtUtc { get; set; }
    public DateTime? RefillNotificationSentAtUtc { get; set; }
    public bool IsActive { get; set; } = true;

    public PrescriptionOrder PrescriptionOrder { get; set; } = null!;
    public AppUser User { get; set; } = null!;
    public Medicine? Medicine { get; set; }
}
