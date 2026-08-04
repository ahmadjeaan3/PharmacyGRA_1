using PharmacyProjectGRA.Application.DTOs.Intelligence;

namespace PharmacyProjectGRA.Application.Abstractions.Intelligence;

public interface IDrugSearchClient
{
    Task<DrugSearchHealthDto?> GetHealthAsync(CancellationToken cancellationToken = default);
    Task<DrugSearchResponseDto?> SearchAsync(
        string query,
        int limit = 5,
        CancellationToken cancellationToken = default);
}
