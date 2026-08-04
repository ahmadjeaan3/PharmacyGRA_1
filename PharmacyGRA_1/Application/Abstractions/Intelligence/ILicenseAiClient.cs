using PharmacyProjectGRA.Application.DTOs.Intelligence;

namespace PharmacyProjectGRA.Application.Abstractions.Intelligence;

public interface ILicenseAiClient
{
    Task<LicenseAiHealthDto?> GetHealthAsync(CancellationToken cancellationToken = default);

    Task<LicenseAiVerificationResponseDto?> VerifyAsync(
        string registeredName,
        string fileName,
        string contentType,
        ReadOnlyMemory<byte> imageBytes,
        CancellationToken cancellationToken = default);
}
