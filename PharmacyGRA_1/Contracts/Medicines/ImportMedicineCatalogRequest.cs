namespace PharmacyProjectGRA.Api.Contracts.Medicines;

public sealed class ImportMedicineCatalogRequest
{
    public IFormFile File { get; set; } = null!;
}

