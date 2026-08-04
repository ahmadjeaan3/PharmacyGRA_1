namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public sealed class PharmacyLicenseDocumentFileDto
{
    public Guid VerificationId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string AbsolutePath { get; set; } = string.Empty;
}

public sealed class StoredPharmacyLicenseDocumentResult
{
    public string StoredFileName { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
}
