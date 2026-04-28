using PharmacyProjectGRA.Application.DTOs.Organizations;

namespace PharmacyProjectGRA.Application.Abstractions.Organizations;

public interface IOrganizationVerificationStorageService
{
    Task<StoredOrganizationDocumentResult> SaveAsync(
        Guid organizationId,
        string originalFileName,
        string? contentType,
        Stream content,
        CancellationToken cancellationToken = default);

    string GetAbsolutePath(string relativePath);
}
