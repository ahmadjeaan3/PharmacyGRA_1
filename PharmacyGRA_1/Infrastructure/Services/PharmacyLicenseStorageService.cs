using Microsoft.Extensions.Hosting;
using PharmacyProjectGRA.Application.Abstractions.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Infrastructure.Services;

public sealed class PharmacyLicenseStorageService(IHostEnvironment environment) : IPharmacyLicenseStorageService
{
    private const string StorageFolderName = "PharmacyLicenseVerification";

    public async Task<StoredPharmacyLicenseDocumentResult> SaveAsync(
        Guid pharmacyId,
        string originalFileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var extension = contentType switch
        {
            "image/png" => ".png",
            "image/jpeg" => ".jpg",
            _ => throw new InvalidOperationException("Only PNG and JPEG pharmacy license images are allowed.")
        };
        var storedFileName = $"{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}{extension}";
        var relativePath = Path.Combine(
            "App_Data",
            StorageFolderName,
            pharmacyId.ToString("N"),
            storedFileName);
        var absolutePath = GetAbsolutePath(relativePath);
        var directory = Path.GetDirectoryName(absolutePath)
            ?? throw new InvalidOperationException("Unable to determine pharmacy license storage directory.");

        Directory.CreateDirectory(directory);
        await using var fileStream = new FileStream(
            absolutePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            useAsync: true);
        await content.CopyToAsync(fileStream, cancellationToken);

        return new StoredPharmacyLicenseDocumentResult
        {
            StoredFileName = storedFileName,
            RelativePath = relativePath,
            ContentType = contentType
        };
    }

    public string GetAbsolutePath(string relativePath)
    {
        if (Path.IsPathRooted(relativePath))
        {
            throw new InvalidOperationException("A stored pharmacy license path must be relative.");
        }

        var storageRoot = Path.GetFullPath(Path.Combine(
            environment.ContentRootPath,
            "App_Data",
            StorageFolderName));
        var absolutePath = Path.GetFullPath(Path.Combine(environment.ContentRootPath, relativePath));
        var requiredPrefix = storageRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!absolutePath.StartsWith(requiredPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Stored pharmacy license path is outside the allowed directory.");
        }

        return absolutePath;
    }

    public void DeleteIfExists(string relativePath)
    {
        var absolutePath = GetAbsolutePath(relativePath);
        if (File.Exists(absolutePath))
        {
            File.Delete(absolutePath);
        }
    }
}
