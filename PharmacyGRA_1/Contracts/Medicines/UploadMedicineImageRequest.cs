namespace PharmacyProjectGRA.Api.Contracts.Medicines;

public sealed class UploadMedicineImageRequest
{
    public required IFormFile File { get; init; }
}
