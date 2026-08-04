using PharmacyProjectGRA.Application.DTOs.Medicines;

namespace PharmacyProjectGRA.Application.Abstractions.Medicines;

public interface IMedicineCatalogImportService
{
    Task<MedicineCatalogImportResultDto> ImportAsync(
        Guid adminUserId,
        string sourceFileName,
        Stream source,
        bool dryRun = false,
        CancellationToken cancellationToken = default);
}
