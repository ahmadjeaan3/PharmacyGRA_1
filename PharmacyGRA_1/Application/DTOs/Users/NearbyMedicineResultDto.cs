namespace PharmacyProjectGRA.Application.DTOs.Users;

public class NearbyMedicineResultDto
{
    public Guid MedicineId { get; set; }
    public string MedicineName { get; set; } = string.Empty;
    public string? ArabicMedicineName { get; set; }
    public string MedicineDisplayName { get; set; } = string.Empty;
    public string? ScientificName { get; set; }
    public string? ArabicScientificName { get; set; }
    public string? Manufacturer { get; set; }
    public string? DosageForm { get; set; }
    public string? Capacity { get; set; }
    public bool RequiresPrescription { get; set; }
    public bool IsAvailable { get; set; }
    public string AvailabilityStatus { get; set; } = string.Empty;
    public decimal? SellingPrice { get; set; }
    public double RankingScore { get; set; }
    public bool IsOutsideSearchRadius { get; set; }
    public int RequestedRadiusMeters { get; set; }
    public UserPharmacySummaryDto Pharmacy { get; set; } = new();
}
