using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Abstractions.Pharmacies;

public interface IPharmacyLicenseStorageService
{
    Task<StoredPharmacyLicenseDocumentResult> SaveAsync(
        Guid pharmacyId,
        string originalFileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default);

    string GetAbsolutePath(string relativePath);
    void DeleteIfExists(string relativePath);
}
