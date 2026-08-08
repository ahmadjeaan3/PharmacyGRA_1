using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public sealed class PharmacyLicenseVerificationService(
    PharmacyDbContext context,
    IPharmacyLicenseStorageService storageService) : IPharmacyLicenseVerificationService
{
    private const long MaxImageSizeBytes = 8 * 1024 * 1024;

    public async Task<PharmacyLicenseVerificationDto> SubmitAsync(
        Guid userId,
        string originalFileName,
        string? contentType,
        long fileSizeBytes,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await context.PharmacyProfiles
            .Include(x => x.AppUser)
            .Include(x => x.LicenseVerifications)
            .SingleOrDefaultAsync(x => x.AppUserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Pharmacy profile was not found for the current user.");

        var safeOriginalFileName = Path.GetFileName(originalFileName);
        if (string.IsNullOrWhiteSpace(safeOriginalFileName))
        {
            throw new InvalidOperationException("Pharmacy license image file name is required.");
        }

        if (fileSizeBytes <= 0)
        {
            throw new InvalidOperationException("Pharmacy license image is empty.");
        }

        if (fileSizeBytes > MaxImageSizeBytes)
        {
            throw new InvalidOperationException("Pharmacy license image size must not exceed 8 MB.");
        }

        var imageBytes = await ReadWithLimitAsync(content, MaxImageSizeBytes, cancellationToken);
        if (imageBytes.LongLength != fileSizeBytes)
        {
            throw new InvalidOperationException("Pharmacy license image size does not match the uploaded content.");
        }

        var detectedContentType = DetectImageContentType(imageBytes)
            ?? throw new InvalidOperationException("Only valid PNG and JPEG pharmacy license images are allowed.");

        StoredPharmacyLicenseDocumentResult? stored = null;
        try
        {
            await using var imageStream = new MemoryStream(imageBytes, writable: false);
            stored = await storageService.SaveAsync(
                pharmacy.Id,
                safeOriginalFileName,
                detectedContentType,
                imageStream,
                cancellationToken);

            foreach (var previous in pharmacy.LicenseVerifications.Where(x => x.IsActive))
            {
                previous.IsActive = false;
            }

            var now = DateTime.UtcNow;
            var verification = new PharmacyLicenseVerification
            {
                PharmacyProfileId = pharmacy.Id,
                Status = PharmacyLicenseVerificationStatuses.Pending,
                IsActive = true,
                RegisteredName = pharmacy.AppUser.FullName.Trim(),
                OriginalFileName = safeOriginalFileName,
                StoredFileName = stored.StoredFileName,
                ContentType = stored.ContentType,
                RelativePath = stored.RelativePath,
                FileSha256 = Convert.ToHexString(SHA256.HashData(imageBytes)).ToLowerInvariant(),
                FileSizeBytes = imageBytes.LongLength,
                NextAttemptAtUtc = now
            };

            pharmacy.IsApproved = false;
            await context.PharmacyLicenseVerifications.AddAsync(verification, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
            return Map(verification);
        }
        catch
        {
            if (stored is not null)
            {
                storageService.DeleteIfExists(stored.RelativePath);
            }

            throw;
        }
    }

    public async Task<PharmacyLicenseVerificationDto> GetMineAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var verification = await context.PharmacyLicenseVerifications
            .AsNoTracking()
            .Where(x => x.PharmacyProfile.AppUserId == userId && x.IsActive)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("No pharmacy license verification has been submitted.");

        return Map(verification);
    }

    public async Task<PharmacyLicenseVerificationDto> GetForAdminAsync(
        Guid pharmacyId,
        CancellationToken cancellationToken = default)
    {
        var pharmacyExists = await context.PharmacyProfiles
            .AsNoTracking()
            .AnyAsync(x => x.Id == pharmacyId, cancellationToken);
        if (!pharmacyExists)
        {
            throw new KeyNotFoundException("Pharmacy was not found.");
        }

        var verification = await context.PharmacyLicenseVerifications
            .AsNoTracking()
            .Where(x => x.PharmacyProfileId == pharmacyId && x.IsActive)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("No pharmacy license verification has been submitted.");

        return Map(verification);
    }

    public async Task<PharmacyLicenseDocumentFileDto> GetMyDocumentAsync(
        Guid userId,
        Guid verificationId,
        CancellationToken cancellationToken = default)
    {
        var verification = await context.PharmacyLicenseVerifications
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == verificationId &&
                     x.IsActive &&
                     x.PharmacyProfile.AppUserId == userId,
                cancellationToken)
            ?? throw new KeyNotFoundException("Pharmacy license document was not found.");

        return MapFile(verification);
    }

    public async Task<PharmacyLicenseDocumentFileDto> GetDocumentForAdminAsync(
        Guid pharmacyId,
        Guid verificationId,
        CancellationToken cancellationToken = default)
    {
        var verification = await context.PharmacyLicenseVerifications
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == verificationId && x.PharmacyProfileId == pharmacyId,
                cancellationToken)
            ?? throw new KeyNotFoundException("Pharmacy license document was not found.");

        return MapFile(verification);
    }

    private PharmacyLicenseDocumentFileDto MapFile(PharmacyLicenseVerification verification)
    {
        var absolutePath = storageService.GetAbsolutePath(verification.RelativePath);
        if (!File.Exists(absolutePath))
        {
            throw new FileNotFoundException("Pharmacy license document file was not found on disk.", absolutePath);
        }

        return new PharmacyLicenseDocumentFileDto
        {
            VerificationId = verification.Id,
            OriginalFileName = verification.OriginalFileName,
            ContentType = verification.ContentType,
            AbsolutePath = absolutePath
        };
    }

    internal static PharmacyLicenseVerificationDto Map(PharmacyLicenseVerification verification) =>
        new()
        {
            VerificationId = verification.Id,
            PharmacyId = verification.PharmacyProfileId,
            Status = verification.Status,
            RegisteredName = verification.RegisteredName,
            OriginalFileName = verification.OriginalFileName,
            ContentType = verification.ContentType,
            FileSizeBytes = verification.FileSizeBytes,
            IsReadable = verification.IsReadable,
            ExtractedName = verification.ExtractedName,
            ParentName = verification.ParentName,
            BirthPlace = verification.BirthPlace,
            BirthYear = verification.BirthYear,
            RegistryNumber = verification.RegistryNumber,
            RegistryDate = verification.RegistryDate,
            DecreeNumber = verification.DecreeNumber,
            DecreeDate = verification.DecreeDate,
            DocumentSerialNumber = verification.DocumentSerialNumber,
            OcrConfidence = verification.OcrConfidence,
            MatchScore = verification.MatchScore,
            MatchThreshold = verification.MatchThreshold,
            IsNameMatch = verification.IsNameMatch,
            RejectionReason = verification.RejectionReason,
            FailureReason = verification.FailureReason,
            ManualReviewNote = verification.ManualReviewNote,
            ManuallyReviewedAtUtc = verification.ManuallyReviewedAtUtc,
            AttemptCount = verification.AttemptCount,
            SubmittedAtUtc = verification.CreatedAtUtc,
            ProcessedAtUtc = verification.ProcessedAtUtc
        };

    private static async Task<byte[]> ReadWithLimitAsync(
        Stream content,
        long maximumBytes,
        CancellationToken cancellationToken)
    {
        await using var output = new MemoryStream();
        var buffer = new byte[81920];
        while (true)
        {
            var read = await content.ReadAsync(buffer, cancellationToken);
            if (read == 0)
            {
                break;
            }

            if (output.Length + read > maximumBytes)
            {
                throw new InvalidOperationException("Pharmacy license image size must not exceed 8 MB.");
            }

            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        return output.ToArray();
    }

    private static string? DetectImageContentType(ReadOnlySpan<byte> content)
    {
        if (content.Length >= 8 &&
            content[0] == 0x89 && content[1] == 0x50 && content[2] == 0x4E && content[3] == 0x47 &&
            content[4] == 0x0D && content[5] == 0x0A && content[6] == 0x1A && content[7] == 0x0A)
        {
            return "image/png";
        }

        if (content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF)
        {
            return "image/jpeg";
        }

        return null;
    }
}
