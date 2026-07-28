namespace PharmacyProjectGRA.Application.DTOs.Admin;

public class HomeTickerItemDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public Guid? PharmacyProfileId { get; set; }
    public string? PharmacyName { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
}

public class SaveHomeTickerItemRequest
{
    public string Type { get; set; } = "Announcement";
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public Guid? PharmacyProfileId { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
}

public class HomeTickerPharmacyOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
