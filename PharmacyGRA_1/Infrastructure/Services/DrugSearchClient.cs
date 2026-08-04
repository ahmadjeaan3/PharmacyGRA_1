using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Application.Abstractions.Intelligence;
using PharmacyProjectGRA.Application.DTOs.Intelligence;
using PharmacyProjectGRA.Infrastructure.Options;

namespace PharmacyProjectGRA.Infrastructure.Services;

public sealed class DrugSearchClient(
    HttpClient httpClient,
    IOptions<DrugSearchServiceOptions> options,
    ILogger<DrugSearchClient> logger) : IDrugSearchClient
{
    private readonly DrugSearchServiceOptions _options = options.Value;

    public async Task<DrugSearchHealthDto?> GetHealthAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return null;
        }

        return await SendAsync<DrugSearchHealthDto>(HttpMethod.Get, "health", null, cancellationToken);
    }

    public async Task<DrugSearchResponseDto?> SearchAsync(
        string query,
        int limit = 5,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        var normalizedLimit = Math.Clamp(limit, 1, 20);
        return await SendAsync<DrugSearchResponseDto>(
            HttpMethod.Post,
            "api/search",
            new { query = query.Trim(), limit = normalizedLimit },
            cancellationToken);
    }

    private async Task<T?> SendAsync<T>(
        HttpMethod method,
        string relativePath,
        object? payload,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, relativePath);
        if (payload is not null)
        {
            request.Content = JsonContent.Create(payload);
        }

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            request.Headers.TryAddWithoutValidation("X-API-Key", _options.ApiKey);
        }

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Drug search service returned HTTP {StatusCode}.", (int)response.StatusCode);
                return default;
            }

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Drug search service request timed out.");
            return default;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Drug search service is unavailable; SQL search will be used.");
            return default;
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Drug search service returned an invalid response.");
            return default;
        }
    }
}
