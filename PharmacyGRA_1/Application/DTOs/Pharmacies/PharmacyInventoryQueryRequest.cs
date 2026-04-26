namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyInventoryQueryRequest
{
    public string? SearchTerm { get; set; }
    public bool AvailableOnly { get; set; } = true;
    public string? StockStatus { get; set; }
    public int? ExpiringWithinDays { get; set; }
}
