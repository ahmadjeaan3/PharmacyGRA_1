namespace PharmacyProjectGRA.Api.Contracts.Pharmacies;

public sealed class UploadPharmacyLicenseRequest
{
    public required IFormFile File { get; init; }
}
