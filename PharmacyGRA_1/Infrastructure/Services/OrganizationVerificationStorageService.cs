using Microsoft.Extensions.Hosting;
using PharmacyProjectGRA.Application.Abstractions.Organizations;
using PharmacyProjectGRA.Application.DTOs.Organizations;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class OrganizationVerificationStorageService(IHostEnvironment environment) : IOrganizationVerificationStorageService
{
    private const string StorageFolderName = "OrganizationVerification";

    public async Task<StoredOrganizationDocumentResult> SaveAsync(
        Guid organizationId,
        string originalFileName,
        string? contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var safeOriginalFileName = Path.GetFileName(originalFileName);
        var extension = Path.GetExtension(safeOriginalFileName);
        var storedFileName = $"{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}{extension}";
        var relativePath = Path.Combine("App_Data", StorageFolderName, organizationId.ToString("N"), storedFileName);
        var absolutePath = GetAbsolutePath(relativePath);
        var directory = Path.GetDirectoryName(absolutePath)
            ?? throw new InvalidOperationException("Unable to determine storage directory for verification document.");

        Directory.CreateDirectory(directory);

        await using var fileStream = new FileStream(
            absolutePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            useAsync: true);

        await content.CopyToAsync(fileStream, cancellationToken);

        return new StoredOrganizationDocumentResult
        {
            StoredFileName = storedFileName,
            RelativePath = relativePath,
            ContentType = string.IsNullOrWhiteSpace(contentType)
                ? GetContentTypeFromExtension(extension)
                : contentType.Trim()
        };
    }

    public string GetAbsolutePath(string relativePath)
    {
        if (Path.IsPathRooted(relativePath))
        {
            return relativePath;
        }

        return Path.GetFullPath(Path.Combine(environment.ContentRootPath, relativePath));
    }

    private static string GetContentTypeFromExtension(string extension) =>
        extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => "application/octet-stream"
        };
}
