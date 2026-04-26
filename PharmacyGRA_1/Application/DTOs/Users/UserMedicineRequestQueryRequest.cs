namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserMedicineRequestQueryRequest
{
    public string? Status { get; set; }
    public int Take { get; set; } = 20;
}
