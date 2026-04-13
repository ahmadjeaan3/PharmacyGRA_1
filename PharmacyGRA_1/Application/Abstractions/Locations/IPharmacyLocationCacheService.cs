using PharmacyProjectGRA.Application.DTOs.Locations;

namespace PharmacyProjectGRA.Application.Abstractions.Locations;

public interface IPharmacyLocationCacheService
{
    Task SaveAsync(IReadOnlyList<PharmacyLocationResponse> pharmacies, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PharmacyLocationResponse>> GetNearbyFromCacheAsync(
        double latitude,
        double longitude,
        int radius,
        CancellationToken cancellationToken = default);
    Task<PharmacyLocationResponse?> GetByPlaceIdAsync(string placeId, CancellationToken cancellationToken = default);
    Task ClearOldCacheAsync(TimeSpan olderThan, CancellationToken cancellationToken = default);
}
