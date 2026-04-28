namespace PharmacyProjectGRA.Application.DTOs.Chat;

public class ChatSessionDetailsDto
{
    public Guid SessionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; }
    public DateTime LastActivityAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
    public bool IsEnded { get; set; }
    public IReadOnlyList<ChatMessageDto> Messages { get; set; } = [];
}
