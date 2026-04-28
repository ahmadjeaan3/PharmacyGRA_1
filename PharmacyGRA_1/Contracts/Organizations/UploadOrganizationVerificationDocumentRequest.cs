namespace PharmacyProjectGRA.Api.Contracts.Organizations;

public class UploadOrganizationVerificationDocumentRequest
{
    public string DocumentType { get; set; } = string.Empty;
    public IFormFile? File { get; set; }
}
