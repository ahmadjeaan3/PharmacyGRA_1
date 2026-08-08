namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public sealed class PharmacyLicenseVerificationDto
{
    public Guid VerificationId { get; set; }
    public Guid PharmacyId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string RegisteredName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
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
    public int AttemptCount { get; set; }
    public DateTime SubmittedAtUtc { get; set; }
    public DateTime? ProcessedAtUtc { get; set; }
}
