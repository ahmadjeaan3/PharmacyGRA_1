using PharmacyProjectGRA.Application.DTOs.Intelligence;

namespace PharmacyProjectGRA.Application.Abstractions.Intelligence;

public interface IPharmacyIntelligenceClient
{
    Task<AiServiceHealthDto?> GetHealthAsync(CancellationToken cancellationToken = default);
    Task<AlternativeMedicineResultDto?> GetAlternativesAsync(
        AlternativeMedicineRequest request,
        CancellationToken cancellationToken = default);
    Task<StockoutPredictionDto?> PredictStockoutAsync(
        StockoutPredictionRequest request,
        CancellationToken cancellationToken = default);
}
