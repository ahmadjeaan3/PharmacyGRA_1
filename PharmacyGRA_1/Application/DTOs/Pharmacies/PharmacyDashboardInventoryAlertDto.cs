namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyDashboardInventoryAlertDto
{
    public Guid InventoryItemId { get; set; }
    public Guid MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int LowStockThreshold { get; set; }
    public DateTime? ExpiryDateUtc { get; set; }
    public int? DaysUntilExpiry { get; set; }
    public string AlertType { get; set; } = string.Empty;
}
