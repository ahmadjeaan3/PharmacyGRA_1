using PharmacyProjectGRA.Application.DTOs.Account;

namespace PharmacyProjectGRA.Application.Abstractions.Account;

public interface IAccountService
{
    Task<AccountProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<AccountProfileDto> UpdateProfileAsync(Guid userId, UpdateAccountProfileRequest request, CancellationToken cancellationToken = default);
    Task<AccountProfileDto> UpdateProfileImageAsync(Guid userId, byte[] imageData, string contentType, CancellationToken cancellationToken = default);
    Task<AccountProfileDto> DeleteProfileImageAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<(byte[] Data, string ContentType)?> GetProfileImageAsync(Guid userId, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
}
