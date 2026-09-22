namespace PharmacyProjectGRA.Application.DTOs.Users;

public class CreateMedicineRequestToPharmacyRequest
{
    public Guid MedicineId { get; set; }
    public int RequestedQuantity { get; set; } = 1;
    public string? Note { get; set; }
    public bool ShareMedicalProfileWithPharmacy { get; set; }
}
