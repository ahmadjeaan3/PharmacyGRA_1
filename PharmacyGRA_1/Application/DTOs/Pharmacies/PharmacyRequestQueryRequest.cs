namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyRequestQueryRequest
{
    public string? Status { get; set; }
    public string? SearchTerm { get; set; }
    public int Take { get; set; } = 20;
}
