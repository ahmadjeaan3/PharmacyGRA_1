using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Domain.Entities;

public class MedicineRequest : BaseEntity
{
    public Guid PharmacyProfileId { get; set; }
    public Guid UserId { get; set; }
    public Guid MedicineId { get; set; }
    public string RequestCode { get; set; } = string.Empty;
    public int RequestedQuantity { get; set; }
    public string? Note { get; set; }
    public string Status { get; set; } = MedicineRequestStatuses.Pending;
    public string? PharmacyResponseNote { get; set; }
    public DateTime? StatusUpdatedAtUtc { get; set; }
    public DateTime? RespondedAtUtc { get; set; }
    public DateTime? SeenAtUtc { get; set; }
    public DateTime? AcceptedAtUtc { get; set; }
    public DateTime? ReadyForPickupAtUtc { get; set; }
    public DateTime? FulfilledAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    public PharmacyProfile PharmacyProfile { get; set; } = null!;
    public AppUser User { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
}
