namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyInventoryItemDto
{
    public Guid InventoryItemId { get; set; }
    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;
    public string? ArabicMedicineName { get; set; }
    public string MedicineDisplayName { get; set; } = string.Empty;

    // صورة الدواء
    public string? ImageUrl { get; set; }

    public string? ScientificName { get; set; }
    public string? ArabicScientificName { get; set; }
    public string? Manufacturer { get; set; }
    public string? DosageForm { get; set; }
    public string? Capacity { get; set; }

    public decimal SellingPrice { get; set; }
    public bool IsPriceVisibleToUsers { get; set; }

    public int Quantity { get; set; }
    public bool IsAvailable { get; set; }

    public DateTime? ExpiryDateUtc { get; set; }
    public int LowStockThreshold { get; set; }
    public DateTime? LastRestockedAtUtc { get; set; }

    public string StockStatus { get; set; } = string.Empty;
    public int? DaysUntilExpiry { get; set; }

    public bool RequiresPrescription { get; set; }
}