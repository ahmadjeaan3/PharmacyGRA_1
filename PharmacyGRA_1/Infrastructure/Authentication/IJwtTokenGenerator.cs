using PharmacyProjectGRA.Application.DTOs.Auth;
using PharmacyProjectGRA.Domain.Entities;
namespace PharmacyProjectGRA.Infrastructure.Authentication;

public interface IJwtTokenGenerator
{
    Task<AuthResponse> GenerateAsync(
        AppUser user,
        IReadOnlyList<string> roles,
        Guid? pharmacyProfileId,
        Guid? organizationProfileId,
        CancellationToken cancellationToken = default);
}
