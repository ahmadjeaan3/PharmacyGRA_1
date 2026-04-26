namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class UpdatePharmacyProfileRequest
{
    public string PharmacyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? TimeZoneId { get; set; }
    public bool HasDeliveryService { get; set; }
}
