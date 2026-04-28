using PharmacyProjectGRA.Application.DTOs.Chat;

namespace PharmacyProjectGRA.Application.Abstractions.Chat;

public interface IChatBotService
{
    Task<IReadOnlyList<ChatSessionSummaryDto>> GetMySessionsAsync(Guid userId, int take = 20, CancellationToken cancellationToken = default);
    Task<ChatSessionDetailsDto> StartSessionAsync(Guid userId, StartChatSessionRequest request, CancellationToken cancellationToken = default);
    Task<ChatSessionDetailsDto> GetSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);
    Task<ChatBotReplyDto> SendMessageAsync(Guid userId, Guid sessionId, SendChatMessageRequest request, CancellationToken cancellationToken = default);
    Task<ChatSessionDetailsDto> EndSessionAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);
}
