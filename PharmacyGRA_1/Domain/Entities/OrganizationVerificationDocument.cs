using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class OrganizationVerificationDocument : BaseEntity
{
    public Guid OrganizationProfileId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public bool IsActive { get; set; } = true;

    public OrganizationProfile OrganizationProfile { get; set; } = null!;
}
