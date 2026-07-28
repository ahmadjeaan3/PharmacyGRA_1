using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class PrescriptionOrderItem : BaseEntity
{
    public Guid PrescriptionOrderId { get; set; }
    public Guid? MedicineId { get; set; }
    public string ExtractedName { get; set; } = string.Empty;
    public string? Strength { get; set; }
    public string? DosageInstructions { get; set; }
    public int RequestedQuantity { get; set; } = 1;
    public int ReservedQuantity { get; set; }
    public decimal ExtractionConfidence { get; set; }

    public PrescriptionOrder PrescriptionOrder { get; set; } = null!;
    public Medicine? Medicine { get; set; }
}
