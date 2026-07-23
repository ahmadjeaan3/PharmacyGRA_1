namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class UpsertPharmacyInventoryRequest
{
    public Guid MedicineId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public bool IsPriceVisibleToUsers { get; set; } = true;
    public bool IsAvailable { get; set; } = true;
    public DateTime? ExpiryDateUtc { get; set; }
    public int LowStockThreshold { get; set; } = 5;
}
