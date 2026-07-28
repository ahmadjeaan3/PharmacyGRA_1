using PharmacyProjectGRA.Application.DTOs.Chat;

namespace PharmacyProjectGRA.Application.Abstractions.Chat;

public interface ISmartPharmacyBotClient
{
    Task<SmartPharmacyBotResponseDto?> AskAsync(
        string question,
        string sessionId,
        CancellationToken cancellationToken = default);
}
