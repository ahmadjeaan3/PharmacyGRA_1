using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Application.Abstractions.Prescriptions;
using PharmacyProjectGRA.Application.DTOs.Prescriptions;
using PharmacyProjectGRA.Infrastructure.Options;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class PrescriptionExtractionClient(
    HttpClient httpClient,
    IOptions<SmartPharmacyBotOptions> options,
    ILogger<PrescriptionExtractionClient> logger) : IPrescriptionExtractionClient
{
    private readonly SmartPharmacyBotOptions _options = options.Value;

    public async Task<PrescriptionExtractionDto?> ExtractAsync(
        byte[] content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
            return null;

        using var request = new HttpRequestMessage(HttpMethod.Post, "extract-prescription")
        {
            Content = JsonContent.Create(new
            {
                file_name = fileName,
                content_type = contentType,
                base64_data = Convert.ToBase64String(content)
            })
        };
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
            request.Headers.Add("X-API-Key", _options.ApiKey);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Prescription extraction returned HTTP {StatusCode}.", (int)response.StatusCode);
                return null;
            }
            return await response.Content.ReadFromJsonAsync<PrescriptionExtractionDto>(cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or TaskCanceledException)
        {
            logger.LogWarning(exception, "Prescription extraction service is unavailable.");
            return null;
        }
    }
}
