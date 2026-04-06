using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Enums;

namespace PharmacyProjectGRA.Domain.Entities;

public class ChatMessage : BaseEntity
{
    public Guid ChatSessionId { get; set; }
    public ChatSenderType SenderType { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;

    public ChatSession ChatSession { get; set; } = null!;
}
