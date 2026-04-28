namespace PharmacyProjectGRA.Application.DTOs.Chat;

public class ChatBotActionDto
{
    public string ActionType { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? Endpoint { get; set; }
    public string? HttpMethod { get; set; }
    public string? Notes { get; set; }
    public string? Url { get; set; }
    public Guid? RelatedEntityId { get; set; }
}
