namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserPharmacyMedicineDto
{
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

    public decimal? SellingPrice { get; set; }

    public bool RequiresPrescription { get; set; }
}