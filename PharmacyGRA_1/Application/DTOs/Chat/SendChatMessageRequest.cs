namespace PharmacyProjectGRA.Application.DTOs.Chat;

public class SendChatMessageRequest
{
    public string Message { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int? RadiusInMeters { get; set; }
    public int? Take { get; set; }
    public string? SortBy { get; set; }
    public string? Source { get; set; }
}
