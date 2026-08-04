using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Abstractions.Pharmacies;

public interface IPharmacyLicenseVerificationService
{
    Task<PharmacyLicenseVerificationDto> SubmitAsync(
        Guid userId,
        string originalFileName,
        string? contentType,
        long fileSizeBytes,
        Stream content,
        CancellationToken cancellationToken = default);

    Task<PharmacyLicenseVerificationDto> GetMineAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<PharmacyLicenseVerificationDto> GetForAdminAsync(
        Guid pharmacyId,
        CancellationToken cancellationToken = default);

    Task<PharmacyLicenseDocumentFileDto> GetMyDocumentAsync(
        Guid userId,
        Guid verificationId,
        CancellationToken cancellationToken = default);

    Task<PharmacyLicenseDocumentFileDto> GetDocumentForAdminAsync(
        Guid pharmacyId,
        Guid verificationId,
        CancellationToken cancellationToken = default);
}
