using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class Medicine : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string? ArabicName { get; set; }
    public string? ArabicNameNormalized { get; set; }
    public string? ImageUrl { get; set; }
    public byte[]? ImageData { get; set; }
    public string? ImageContentType { get; set; }
    public string? ScientificName { get; set; }
    public string? ArabicScientificName { get; set; }
    public string? ArabicScientificNameNormalized { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }
    public int QuantityInStock { get; set; }
    public string? Manufacturer { get; set; }
    public string? DosageForm { get; set; }
    public string? PackageSize { get; set; }
    public string? Capacity { get; set; }
    public string? Composition { get; set; }
    public string? Description { get; set; }
    public bool RequiresPrescription { get; set; }
    public ICollection<MedicineAlias> Aliases { get; set; } = [];
    public ICollection<InventoryItem> InventoryItems { get; set; } = [];
    public ICollection<MedicineRequest> MedicineRequests { get; set; } = [];
    public ICollection<MedicineRequest> SuggestedAlternativeForRequests { get; set; } = [];
    public ICollection<MedicineDonationOffer> DonationOffers { get; set; } = [];
    public ICollection<MedicineAssistanceRequest> AssistanceRequests { get; set; } = [];
}
