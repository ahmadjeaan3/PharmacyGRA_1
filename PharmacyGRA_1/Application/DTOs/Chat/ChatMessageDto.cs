namespace PharmacyProjectGRA.Application.DTOs.Chat;

public class ChatMessageDto
{
    public Guid MessageId { get; set; }
    public string SenderType { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; }
}
