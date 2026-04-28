namespace PharmacyProjectGRA.Application.DTOs.Organizations;

public class OrganizationVerificationDocumentFileDto
{
    public Guid DocumentId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string AbsolutePath { get; set; } = string.Empty;
}
