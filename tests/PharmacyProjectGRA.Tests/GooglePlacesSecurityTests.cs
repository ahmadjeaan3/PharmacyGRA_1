using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Infrastructure.Options;
using PharmacyProjectGRA.Infrastructure.Services;

namespace PharmacyProjectGRA.Tests;

public sealed class GooglePlacesSecurityTests
{
    [Fact]
    public async Task PlaceDetails_ReturnsBackendPhotoProxyWithoutApiKey()
    {
        const string apiKey = "test-key-that-must-never-reach-the-client";
        const string payload = """
            {
              "result": {
                "name": "Test Pharmacy",
                "formatted_address": "Test Address",
                "geometry": { "location": { "lat": 24.7, "lng": 46.7 } },
                "photos": [{ "photo_reference": "photo/reference+value" }]
              }
            }
            """;

        using var httpClient = new HttpClient(new StaticResponseHandler(payload));
        var options = Options.Create(new GooglePlacesOptions { ApiKey = apiKey });
        var service = new GooglePlacesService(httpClient, options, NullLogger<GooglePlacesService>.Instance);

        var result = await service.GetPlaceDetailsAsync("place-id");

        Assert.NotNull(result);
        Assert.StartsWith("/api/pharmacies/photo?reference=", result.PhotoUrl);
        Assert.DoesNotContain(apiKey, result.PhotoUrl, StringComparison.Ordinal);
        Assert.DoesNotContain("maps.googleapis.com", result.PhotoUrl, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class StaticResponseHandler(string payload) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };

            return Task.FromResult(response);
        }
    }
}
