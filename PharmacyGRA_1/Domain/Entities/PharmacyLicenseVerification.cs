using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Domain.Entities;

public class PharmacyLicenseVerification : BaseEntity
{
    public Guid PharmacyProfileId { get; set; }
    public string Status { get; set; } = PharmacyLicenseVerificationStatuses.Pending;
    public bool IsActive { get; set; } = true;

    public string RegisteredName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public string FileSha256 { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }

    public bool? IsReadable { get; set; }
    public string? ExtractedName { get; set; }
    public string? ParentName { get; set; }
    public string? BirthPlace { get; set; }
    public string? BirthYear { get; set; }
    public string? RegistryNumber { get; set; }
    public string? RegistryDate { get; set; }
    public string? DecreeNumber { get; set; }
    public string? DecreeDate { get; set; }
    public string? DocumentSerialNumber { get; set; }
    public double? OcrConfidence { get; set; }
    public double? MatchScore { get; set; }
    public double? MatchThreshold { get; set; }
    public bool? IsNameMatch { get; set; }
    public string? RejectionReason { get; set; }
    public string? FailureReason { get; set; }
    public string? ManualReviewNote { get; set; }
    public DateTime? ManuallyReviewedAtUtc { get; set; }
    public string? AiRequestId { get; set; }
    public long? AiLatencyMs { get; set; }

    public int AttemptCount { get; set; }
    public DateTime? LastAttemptAtUtc { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
    public DateTime? ProcessingStartedAtUtc { get; set; }
    public DateTime? ProcessedAtUtc { get; set; }

    public PharmacyProfile PharmacyProfile { get; set; } = null!;
}
