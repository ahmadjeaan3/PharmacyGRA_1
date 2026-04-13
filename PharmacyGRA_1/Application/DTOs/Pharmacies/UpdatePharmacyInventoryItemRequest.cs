namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class UpdatePharmacyInventoryItemRequest
{
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public bool IsAvailable { get; set; } = true;
    public DateTime? ExpiryDateUtc { get; set; }
}
