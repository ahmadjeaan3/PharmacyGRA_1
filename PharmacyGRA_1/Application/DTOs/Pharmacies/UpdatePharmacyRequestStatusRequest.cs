namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class UpdatePharmacyRequestStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? PharmacyResponseNote { get; set; }
}
