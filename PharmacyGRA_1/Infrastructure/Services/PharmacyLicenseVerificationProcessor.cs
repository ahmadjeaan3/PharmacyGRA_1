using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Application.Abstractions.Intelligence;
using PharmacyProjectGRA.Application.Abstractions.Notifications;
using PharmacyProjectGRA.Application.Abstractions.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Intelligence;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Options;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public sealed class PharmacyLicenseVerificationProcessor(
    PharmacyDbContext context,
    IPharmacyLicenseStorageService storageService,
    ILicenseAiClient licenseAiClient,
    INotificationService notificationService,
    IOptions<LicenseAiServiceOptions> options,
    ILogger<PharmacyLicenseVerificationProcessor> logger)
{
    private readonly LicenseAiServiceOptions _options = options.Value;

    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return false;
        }

        var now = DateTime.UtcNow;
        var staleBefore = now.AddMinutes(-_options.StaleProcessingMinutes);
        var staleItems = await context.PharmacyLicenseVerifications
            .Where(x => x.IsActive &&
                        x.Status == PharmacyLicenseVerificationStatuses.Processing &&
                        x.ProcessingStartedAtUtc < staleBefore)
            .ToListAsync(cancellationToken);
        foreach (var stale in staleItems)
        {
            stale.Status = PharmacyLicenseVerificationStatuses.Pending;
            stale.ProcessingStartedAtUtc = null;
            stale.NextAttemptAtUtc = now;
        }

        if (staleItems.Count > 0)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        var verification = await context.PharmacyLicenseVerifications
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.AppUser)
            .Where(x => x.IsActive &&
                        x.Status == PharmacyLicenseVerificationStatuses.Pending &&
                        (x.NextAttemptAtUtc == null || x.NextAttemptAtUtc <= now))
            .OrderBy(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (verification is null)
        {
            return false;
        }

        verification.Status = PharmacyLicenseVerificationStatuses.Processing;
        verification.AttemptCount++;
        verification.LastAttemptAtUtc = now;
        verification.ProcessingStartedAtUtc = now;
        verification.NextAttemptAtUtc = null;
        verification.FailureReason = null;
        await context.SaveChangesAsync(cancellationToken);

        try
        {
            var absolutePath = storageService.GetAbsolutePath(verification.RelativePath);
            if (!File.Exists(absolutePath))
            {
                throw new FileNotFoundException("Stored pharmacy license image was not found.", absolutePath);
            }

            var imageBytes = await File.ReadAllBytesAsync(absolutePath, cancellationToken);
            var response = await licenseAiClient.VerifyAsync(
                verification.RegisteredName,
                verification.OriginalFileName,
                verification.ContentType,
                imageBytes,
                cancellationToken);

            if (response is null)
            {
                await RecordFailureAsync(verification, cancellationToken);
                return true;
            }

            ApplyAiResult(verification, response);
            await context.SaveChangesAsync(cancellationToken);
            await NotifyResultSafelyAsync(verification, cancellationToken);

            logger.LogInformation(
                "Pharmacy license verification {VerificationId} completed with status {Status} and match score {MatchScore}.",
                verification.Id,
                verification.Status,
                verification.MatchScore);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Pharmacy license verification {VerificationId} failed.", verification.Id);
            await RecordFailureAsync(verification, cancellationToken);
            return true;
        }
    }

    private void ApplyAiResult(
        PharmacyLicenseVerification verification,
        LicenseAiVerificationResponseDto response)
    {
        var extracted = response.Extracted;
        var match = response.Match;
        var now = DateTime.UtcNow;

        verification.IsReadable = response.IsReadable;
        verification.ExtractedName = extracted?.FullName;
        verification.ParentName = extracted?.ParentName;
        verification.BirthPlace = extracted?.BirthPlace;
        verification.BirthYear = extracted?.BirthYear;
        verification.RegistryNumber = extracted?.RegistryNumber;
        verification.RegistryDate = extracted?.RegistryDate;
        verification.DecreeNumber = extracted?.DecreeNumber;
        verification.DecreeDate = extracted?.DecreeDate;
        verification.DocumentSerialNumber = extracted?.DocumentSerialNumber;
        verification.OcrConfidence = extracted?.OcrAverageConfidence;
        verification.MatchScore = match?.MatchScore;
        verification.MatchThreshold = match?.Threshold;
        verification.IsNameMatch = match?.IsMatch;
        verification.RejectionReason = response.RejectionReason;
        verification.AiRequestId = response.RequestId;
        verification.AiLatencyMs = response.LatencyMs;
        verification.FailureReason = null;
        verification.ProcessingStartedAtUtc = null;
        verification.NextAttemptAtUtc = null;
        verification.ProcessedAtUtc = now;
        verification.Status = response.Success && response.IsReadable && match?.IsMatch == true
            ? PharmacyLicenseVerificationStatuses.Matched
            : PharmacyLicenseVerificationStatuses.NeedsReview;
    }

    private async Task RecordFailureAsync(
        PharmacyLicenseVerification verification,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        verification.ProcessingStartedAtUtc = null;
        verification.FailureReason = "License verification service is temporarily unavailable.";

        if (verification.AttemptCount < _options.MaxProcessingAttempts)
        {
            verification.Status = PharmacyLicenseVerificationStatuses.Pending;
            verification.NextAttemptAtUtc = now.AddSeconds(_options.RetryDelaySeconds * verification.AttemptCount);
            verification.ProcessedAtUtc = null;
        }
        else
        {
            verification.Status = PharmacyLicenseVerificationStatuses.Failed;
            verification.NextAttemptAtUtc = null;
            verification.ProcessedAtUtc = now;
        }

        await context.SaveChangesAsync(cancellationToken);

        if (verification.Status == PharmacyLicenseVerificationStatuses.Failed)
        {
            await NotifyResultSafelyAsync(verification, cancellationToken);
        }
    }

    private async Task NotifyResultSafelyAsync(
        PharmacyLicenseVerification verification,
        CancellationToken cancellationToken)
    {
        try
        {
            var (title, message) = verification.Status switch
            {
                PharmacyLicenseVerificationStatuses.Matched =>
                    ("تم فحص ترخيص الصيدلية", "تمت قراءة الترخيص بنجاح، وأصبح جاهزاً للمراجعة النهائية من الإدارة."),
                PharmacyLicenseVerificationStatuses.NeedsReview =>
                    ("الترخيص بحاجة إلى مراجعة", "تعذر تأكيد تطابق بيانات الترخيص آلياً. ستراجعه الإدارة قبل اتخاذ القرار."),
                _ =>
                    ("تعذر فحص الترخيص", "تعذر إكمال الفحص الآلي بعد عدة محاولات. يمكنك إعادة رفع صورة واضحة للترخيص.")
            };

            await notificationService.CreateAsync(
                verification.PharmacyProfile.AppUserId,
                NotificationTypes.PharmacyLicenseVerificationUpdated,
                title,
                message,
                verification.Id,
                nameof(PharmacyLicenseVerification),
                cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Could not create the notification for pharmacy license verification {VerificationId}.",
                verification.Id);
        }
    }
}
