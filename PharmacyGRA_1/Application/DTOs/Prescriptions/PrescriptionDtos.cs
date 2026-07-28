using System.Text.Json.Serialization;

namespace PharmacyProjectGRA.Application.DTOs.Prescriptions;

public class ExtractedPrescriptionMedicineDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    [JsonPropertyName("strength")]
    public string? Strength { get; set; }
    [JsonPropertyName("dosage_instructions")]
    public string? DosageInstructions { get; set; }
    [JsonPropertyName("quantity")]
    public int Quantity { get; set; } = 1;
    [JsonPropertyName("confidence")]
    public decimal Confidence { get; set; }
}

public class PrescriptionExtractionDto
{
    [JsonPropertyName("is_printed_and_readable")]
    public bool IsPrintedAndReadable { get; set; }
    [JsonPropertyName("rejection_reason")]
    public string? RejectionReason { get; set; }
    [JsonPropertyName("medicines")]
    public IReadOnlyList<ExtractedPrescriptionMedicineDto> Medicines { get; set; } = [];
}

public class PrescriptionItemDto
{
    public Guid Id { get; set; }
    public Guid? MedicineId { get; set; }
    public string ExtractedName { get; set; } = string.Empty;
    public string? MatchedMedicineName { get; set; }
    public string? ScientificName { get; set; }
    public string? Strength { get; set; }
    public string? DosageInstructions { get; set; }
    public int RequestedQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public decimal ExtractionConfidence { get; set; }
}

public class PrescriptionPharmacyMatchDto
{
    public Guid PharmacyId { get; set; }
    public string PharmacyName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double? DistanceMeters { get; set; }
    public int AvailableItems { get; set; }
    public int TotalItems { get; set; }
    public decimal MatchPercentage { get; set; }
    public bool HasCompletePrescription { get; set; }
}

public class PrescriptionOrderDto
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public Guid? PharmacyId { get; set; }
    public string? PharmacyName { get; set; }
    public decimal MatchPercentage { get; set; }
    public DateTime? ReservedUntilUtc { get; set; }
    public string? QrPayload { get; set; }
    public IReadOnlyList<string> Warnings { get; set; } = [];
    public IReadOnlyList<PrescriptionItemDto> Items { get; set; } = [];
    public IReadOnlyList<PrescriptionPharmacyMatchDto> PharmacyMatches { get; set; } = [];
    public bool DoseRemindersEnabled { get; set; }
    public bool RefillReminderEnabled { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class ReservePrescriptionRequest
{
    public Guid PharmacyId { get; set; }
}

public class UpdatePrescriptionStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? PickupCode { get; set; }
}

public class ActivatePrescriptionRemindersRequest
{
    public bool DoseRemindersEnabled { get; set; } = true;
    public bool RefillReminderEnabled { get; set; } = true;
    public TimeOnly ReminderTime { get; set; } = new(9, 0);
    public int DurationDays { get; set; } = 30;
    public int RefillAfterDays { get; set; } = 25;
}
