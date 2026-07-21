namespace PharmacyProjectGRA.Application.DTOs.Donations;

public class MedicineAssistanceRequestQueryRequest
{
    public string? Status { get; set; }
    public int Take { get; set; } = 50;
}
