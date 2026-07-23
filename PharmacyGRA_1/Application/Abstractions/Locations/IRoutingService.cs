using PharmacyProjectGRA.Application.DTOs.Locations;

namespace PharmacyProjectGRA.Application.Abstractions.Locations;

public interface IRoutingService
{
    Task<RoutePathResult?> GetDrivingRouteAsync(
        double originLatitude,
        double originLongitude,
        double destinationLatitude,
        double destinationLongitude,
        CancellationToken cancellationToken = default);
}
