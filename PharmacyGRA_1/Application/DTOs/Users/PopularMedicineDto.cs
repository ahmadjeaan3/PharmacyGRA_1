using System;

namespace PharmacyProjectGRA.Application.DTOs.Users
{
    public class PopularMedicineDto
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

        // صورة الدواء
        public string? ImageUrl { get; set; }

        public bool RequiresPrescription { get; set; }

        public int SearchCount { get; set; }

        public decimal? LowestPrice { get; set; }

        public int AvailablePharmaciesCount { get; set; }
    }
}