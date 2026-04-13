namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserSearchHistoryDto
{
    public Guid Id { get; set; }
    public string SearchType { get; set; } = string.Empty;
    public string Query { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int? RadiusInMeters { get; set; }
    public int ResultCount { get; set; }
    public DateTime SearchedAtUtc { get; set; }
}
