namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyOpenStatusDto
{
    public Guid PharmacyId { get; set; }
    public bool IsOpenNow { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public DateTime LocalDateTime { get; set; }
    public string TimeZoneId { get; set; } = string.Empty;
}
