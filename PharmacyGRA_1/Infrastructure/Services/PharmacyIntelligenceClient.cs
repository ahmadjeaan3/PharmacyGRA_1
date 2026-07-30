using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Application.Abstractions.Intelligence;
using PharmacyProjectGRA.Application.DTOs.Intelligence;
using PharmacyProjectGRA.Infrastructure.Options;

namespace PharmacyProjectGRA.Infrastructure.Services;

public sealed class PharmacyIntelligenceClient(
    HttpClient httpClient,
    IOptions<SmartPharmacyBotOptions> options,
    ILogger<PharmacyIntelligenceClient> logger) : IPharmacyIntelligenceClient
{
    private readonly SmartPharmacyBotOptions _options = options.Value;

    public Task<AiServiceHealthDto?> GetHealthAsync(CancellationToken cancellationToken = default) =>
        SendAsync<AiServiceHealthDto>(HttpMethod.Get, "health", null, cancellationToken);

    public Task<AlternativeMedicineResultDto?> GetAlternativesAsync(
        AlternativeMedicineRequest request,
        CancellationToken cancellationToken = default) =>
        SendAsync<AlternativeMedicineResultDto>(
            HttpMethod.Post,
            "alternatives",
            new { medicine_name = request.MedicineName, top_n = request.TopN },
            cancellationToken);

    public Task<StockoutPredictionDto?> PredictStockoutAsync(
        StockoutPredictionRequest request,
        CancellationToken cancellationToken = default) =>
        SendAsync<StockoutPredictionDto>(
            HttpMethod.Post,
            "predict-stockout",
            new
            {
                stock_quantity = request.StockQuantity,
                quantity_sold = request.QuantitySold,
                avg_daily_consumption = request.AvgDailyConsumption,
                last7_days_sales = request.Last7DaysSales,
                last30_days_sales = request.Last30DaysSales,
                month = request.Month
            },
            cancellationToken);

    private async Task<T?> SendAsync<T>(
        HttpMethod method,
        string path,
        object? payload,
        CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
            return default;

        using var message = new HttpRequestMessage(method, path);
        if (payload is not null)
            message.Content = JsonContent.Create(payload);
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
            message.Headers.Add("X-API-Key", _options.ApiKey);

        try
        {
            using var response = await httpClient.SendAsync(message, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("AI intelligence endpoint {Path} returned HTTP {StatusCode}.", path, (int)response.StatusCode);
                return default;
            }

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or TaskCanceledException)
        {
            logger.LogWarning(exception, "AI intelligence endpoint {Path} is unavailable.", path);
            return default;
        }
    }
}
