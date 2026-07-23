using System.Globalization;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Application.Abstractions.Locations;
using PharmacyProjectGRA.Application.DTOs.Locations;
using PharmacyProjectGRA.Infrastructure.Integration;
using PharmacyProjectGRA.Infrastructure.Options;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class RoutingService(
    HttpClient httpClient,
    IOptions<RoutingOptions> options,
    ILogger<RoutingService> logger) : IRoutingService
{
    private readonly RoutingOptions _options = options.Value;

    public async Task<RoutePathResult?> GetDrivingRouteAsync(
        double originLatitude,
        double originLongitude,
        double destinationLatitude,
        double destinationLongitude,
        CancellationToken cancellationToken = default)
    {
        var origin = FormatCoordinate(originLongitude, originLatitude);
        var destination = FormatCoordinate(destinationLongitude, destinationLatitude);
        var url = $"{_options.BaseUrl.TrimEnd('/')}/route/v1/{_options.Profile}/{origin};{destination}?overview=full&geometries=geojson&steps=false";

        try
        {
            using var response = await httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Routing provider returned status code {StatusCode}.", response.StatusCode);
                return null;
            }

            var payload = await response.Content.ReadFromJsonAsync<RoutingResponseModel>(cancellationToken);
            var route = payload?.Code == "Ok" ? payload.Routes.FirstOrDefault() : null;
            if (route is null || route.Geometry.Coordinates.Count < 2)
            {
                return null;
            }

            return new RoutePathResult
            {
                DistanceMeters = route.Distance,
                DurationSeconds = route.Duration,
                Coordinates = route.Geometry.Coordinates
                    .Where(coordinate => coordinate.Length >= 2)
                    .Select(coordinate => new RouteCoordinateDto
                    {
                        Latitude = coordinate[1],
                        Longitude = coordinate[0]
                    })
                    .ToList()
            };
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(exception, "Routing provider could not calculate a route.");
            return null;
        }
    }

    private static string FormatCoordinate(double longitude, double latitude) =>
        $"{longitude.ToString(CultureInfo.InvariantCulture)},{latitude.ToString(CultureInfo.InvariantCulture)}";
}
