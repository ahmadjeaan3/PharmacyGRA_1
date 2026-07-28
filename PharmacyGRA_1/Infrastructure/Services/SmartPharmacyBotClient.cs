using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Application.Abstractions.Chat;
using PharmacyProjectGRA.Application.DTOs.Chat;
using PharmacyProjectGRA.Infrastructure.Options;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class SmartPharmacyBotClient(
    HttpClient httpClient,
    IOptions<SmartPharmacyBotOptions> options,
    ILogger<SmartPharmacyBotClient> logger) : ISmartPharmacyBotClient
{
    private readonly SmartPharmacyBotOptions _options = options.Value;

    public async Task<SmartPharmacyBotResponseDto?> AskAsync(
        string question,
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return null;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "ask")
        {
            Content = JsonContent.Create(new
            {
                question,
                session_id = sessionId
            })
        };

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            request.Headers.Add("X-API-Key", _options.ApiKey);
        }

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Smart pharmacy bot returned HTTP {StatusCode}.",
                    (int)response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<SmartPharmacyBotResponseDto>(
                cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Smart pharmacy bot request timed out.");
            return null;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(
                exception,
                "Smart pharmacy bot is unavailable; the local assistant will be used.");
            return null;
        }
        catch (JsonException exception)
        {
            logger.LogWarning(
                exception,
                "Smart pharmacy bot returned an invalid response; the local assistant will be used.");
            return null;
        }
    }
}
