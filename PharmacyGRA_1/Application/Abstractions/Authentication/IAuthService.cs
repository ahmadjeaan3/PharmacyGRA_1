using PharmacyProjectGRA.Application.DTOs.Auth;
namespace PharmacyProjectGRA.Application.Abstractions.Authentication;

public interface IAuthService
{
    Task<AuthResponse> RegisterUserAsync(RegisterUserRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> RegisterPharmacyAsync(RegisterPharmacyRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> RegisterOrganizationAsync(RegisterOrganizationRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> RegisterWarehouseAsync(RegisterWarehouseRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<ForgotPasswordResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
}
