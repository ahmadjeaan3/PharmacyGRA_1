using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Application.Abstractions.Locations;
using PharmacyProjectGRA.Application.DTOs.Locations;
using PharmacyProjectGRA.Infrastructure.Integration;
using PharmacyProjectGRA.Infrastructure.Options;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class GooglePlacesService(
    HttpClient httpClient,
    IOptions<GooglePlacesOptions> options,
    ILogger<GooglePlacesService> logger) : IGooglePlacesService
{
    private readonly GooglePlacesOptions _options = options.Value;

    public async Task<IReadOnlyList<PharmacyLocationResponse>> SearchNearbyAsync(
        double latitude,
        double longitude,
        int radius = 2000,
        CancellationToken cancellationToken = default)
    {
        var request = new PharmacyLocationSearchRequest
        {
            Latitude = latitude,
            Longitude = longitude,
            Radius = radius <= 0 ? _options.DefaultRadius : radius
        };

        return await SearchWithDetailsAsync(request, cancellationToken);
    }

    public async Task<IReadOnlyList<PharmacyLocationResponse>> SearchWithDetailsAsync(
        PharmacyLocationSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureApiKeyConfigured();
        var places = await SearchNearbyPlacesAsync(request, cancellationToken);
        var results = new List<PharmacyLocationResponse>();

        foreach (var place in places)
        {
            var details = await GetPlaceDetailsAsync(place.PlaceId, cancellationToken);
            if (details is not null)
            {
                details.Distance = DistanceHelper.CalculateDistanceMeters(
                    request.Latitude,
                    request.Longitude,
                    details.Latitude,
                    details.Longitude);

                results.Add(details);
            }

            await Task.Delay(100, cancellationToken);
        }

        return results
            .OrderBy(x => x.Distance)
            .Take(request.MaxResults)
            .ToList();
    }

    public async Task<PharmacyLocationResponse?> GetPlaceDetailsAsync(
        string placeId,
        CancellationToken cancellationToken = default)
    {
        EnsureApiKeyConfigured();

        try
        {
            var detailsUrl =
                $"https://maps.googleapis.com/maps/api/place/details/json?place_id={placeId}" +
                $"&fields=name,formatted_address,geometry,rating,user_ratings_total,opening_hours,types,photo,business_status" +
                $"&key={_options.ApiKey}&language={_options.DefaultLanguage}";

            using var response = await httpClient.GetAsync(detailsUrl, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            using var document = JsonDocument.Parse(json);
            var result = document.RootElement.GetProperty("result");

            var pharmacy = new PharmacyLocationResponse
            {
                PlaceId = placeId,
                Name = result.GetProperty("name").GetString() ?? string.Empty,
                Address = result.GetProperty("formatted_address").GetString() ?? string.Empty,
                Latitude = result.GetProperty("geometry").GetProperty("location").GetProperty("lat").GetDouble(),
                Longitude = result.GetProperty("geometry").GetProperty("location").GetProperty("lng").GetDouble(),
                Rating = result.TryGetProperty("rating", out var rating) ? rating.GetDouble() : 0,
                TotalRatings = result.TryGetProperty("user_ratings_total", out var totalRatings) ? totalRatings.GetInt32() : 0,
                IsOpenNow = result.TryGetProperty("opening_hours", out var openingHours) &&
                            openingHours.TryGetProperty("open_now", out var openNow) &&
                            openNow.GetBoolean(),
                LastUpdated = DateTime.UtcNow,
                GoogleMapsUrl = $"https://www.google.com/maps/place/?q=place_id:{placeId}"
            };

            if (result.TryGetProperty("types", out var types))
            {
                pharmacy.Types = types.EnumerateArray()
                    .Select(x => x.GetString())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Cast<string>()
                    .ToList();
            }

            if (result.TryGetProperty("photos", out var photos) && photos.GetArrayLength() > 0)
            {
                var photoReference = photos[0].GetProperty("photo_reference").GetString();
                if (!string.IsNullOrWhiteSpace(photoReference))
                {
                    pharmacy.PhotoUrl =
                        $"/api/pharmacies/photo?reference={Uri.EscapeDataString(photoReference)}";
                }
            }

            return pharmacy;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get Google Place details for {PlaceId}", placeId);
            return null;
        }
    }

    public async Task<GooglePlacePhotoResponse?> GetPhotoAsync(
        string photoReference,
        CancellationToken cancellationToken = default)
    {
        EnsureApiKeyConfigured();

        if (string.IsNullOrWhiteSpace(photoReference))
        {
            return null;
        }

        var photoUrl =
            $"https://maps.googleapis.com/maps/api/place/photo?maxwidth=800" +
            $"&photo_reference={Uri.EscapeDataString(photoReference)}" +
            $"&key={Uri.EscapeDataString(_options.ApiKey)}";

        using var response = await httpClient.GetAsync(photoUrl, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Google Places photo request failed with status {StatusCode}", response.StatusCode);
            return null;
        }

        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
        return new GooglePlacePhotoResponse(content, contentType);
    }

    private async Task<List<GooglePlaceModel>> SearchNearbyPlacesAsync(
        PharmacyLocationSearchRequest request,
        CancellationToken cancellationToken)
    {
        var url = BuildNearbySearchUrl(request);
        logger.LogInformation(
            "Searching Google Places near {Latitude}, {Longitude} within {Radius} meters",
            request.Latitude,
            request.Longitude,
            request.Radius);

        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var placesResponse = JsonSerializer.Deserialize<GooglePlacesResponseModel>(json);

        if (placesResponse is null)
        {
            throw new InvalidOperationException("Unable to parse Google Places response.");
        }

        if (placesResponse.Status is not ("OK" or "ZERO_RESULTS"))
        {
            throw new InvalidOperationException($"Google Places API returned status '{placesResponse.Status}'.");
        }

        return placesResponse.Results;
    }

    private string BuildNearbySearchUrl(PharmacyLocationSearchRequest request)
    {
        var url =
            $"{_options.BaseUrl}?location={request.Latitude.ToString(CultureInfo.InvariantCulture)},{request.Longitude.ToString(CultureInfo.InvariantCulture)}" +
            $"&radius={request.Radius}&type={request.Type}&key={_options.ApiKey}&language={_options.DefaultLanguage}";

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            url += $"&keyword={Uri.EscapeDataString(request.Keyword)}";
        }

        if (request.OpenNow)
        {
            url += "&opennow=true";
        }

        return url;
    }

    private void EnsureApiKeyConfigured()
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException("Google Places is not configured on the server.");
        }
    }
}
