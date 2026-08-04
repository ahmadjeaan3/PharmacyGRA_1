using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Application.Abstractions.Intelligence;
using PharmacyProjectGRA.Application.DTOs.Intelligence;
using PharmacyProjectGRA.Infrastructure.Options;

namespace PharmacyProjectGRA.Infrastructure.Services;

public sealed class LicenseAiClient(
    HttpClient httpClient,
    IOptions<LicenseAiServiceOptions> options,
    ILogger<LicenseAiClient> logger) : ILicenseAiClient
{
    private readonly LicenseAiServiceOptions _options = options.Value;

    public async Task<LicenseAiHealthDto?> GetHealthAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return null;
        }

        return await SendAsync<LicenseAiHealthDto>(HttpMethod.Get, "health/live", null, cancellationToken);
    }

    public async Task<LicenseAiVerificationResponseDto?> VerifyAsync(
        string registeredName,
        string fileName,
        string contentType,
        ReadOnlyMemory<byte> imageBytes,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return null;
        }

        var payload = new
        {
            registered_name = registeredName,
            file_name = fileName,
            content_type = contentType,
            base64_data = Convert.ToBase64String(imageBytes.Span)
        };

        return await SendAsync<LicenseAiVerificationResponseDto>(
            HttpMethod.Post,
            "verify-license",
            payload,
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
                logger.LogWarning("License AI service returned HTTP {StatusCode}.", (int)response.StatusCode);
                return default;
            }

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("License AI service request timed out.");
            return default;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "License AI service is unavailable.");
            return default;
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "License AI service returned an invalid response.");
            return default;
        }
    }
}
