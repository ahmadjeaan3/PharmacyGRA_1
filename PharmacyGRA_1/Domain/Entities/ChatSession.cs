using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class ChatSession : BaseEntity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime LastActivityAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAtUtc { get; set; }

    public AppUser User { get; set; } = null!;
    public ICollection<ChatMessage> Messages { get; set; } = [];
}
