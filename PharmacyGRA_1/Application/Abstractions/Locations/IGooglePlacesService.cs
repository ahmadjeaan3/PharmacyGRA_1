using PharmacyProjectGRA.Application.DTOs.Locations;

namespace PharmacyProjectGRA.Application.Abstractions.Locations;

public interface IGooglePlacesService
{
    Task<IReadOnlyList<PharmacyLocationResponse>> SearchNearbyAsync(
        double latitude,
        double longitude,
        int radius = 2000,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PharmacyLocationResponse>> SearchWithDetailsAsync(
        PharmacyLocationSearchRequest request,
        CancellationToken cancellationToken = default);

    Task<PharmacyLocationResponse?> GetPlaceDetailsAsync(
        string placeId,
        CancellationToken cancellationToken = default);

    Task<GooglePlacePhotoResponse?> GetPhotoAsync(
        string photoReference,
        CancellationToken cancellationToken = default);
}
