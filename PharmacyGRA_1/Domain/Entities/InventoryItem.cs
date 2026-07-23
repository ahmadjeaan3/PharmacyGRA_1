using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class InventoryItem : BaseEntity
{
    public Guid PharmacyProfileId { get; set; }
    public Guid MedicineId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public bool IsPriceVisibleToUsers { get; set; } = true;
    public bool IsAvailable { get; set; } = true;
    public DateTime? ExpiryDateUtc { get; set; }
    public int LowStockThreshold { get; set; } = 5;
    public DateTime? LastRestockedAtUtc { get; set; }

    public PharmacyProfile PharmacyProfile { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
}
