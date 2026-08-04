using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Application.Abstractions.Authentication;

public interface IPasswordResetDeliveryService
{
    Task<string?> SendAsync(
        AppUser user,
        string encodedToken,
        CancellationToken cancellationToken = default);
}
