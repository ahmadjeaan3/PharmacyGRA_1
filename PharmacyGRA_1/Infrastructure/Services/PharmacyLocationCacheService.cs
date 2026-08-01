using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Locations;
using PharmacyProjectGRA.Application.DTOs.Locations;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class PharmacyLocationCacheService(PharmacyDbContext context) : IPharmacyLocationCacheService
{
    private static readonly SemaphoreSlim SaveLock = new(1, 1);

    public async Task SaveAsync(IReadOnlyList<PharmacyLocationResponse> pharmacies, CancellationToken cancellationToken = default)
    {
        var normalizedPharmacies = pharmacies
            .Where(x => !string.IsNullOrWhiteSpace(x.PlaceId))
            .GroupBy(x => x.PlaceId, StringComparer.OrdinalIgnoreCase)
            .Select(x => x.First())
            .OrderBy(x => x.PlaceId, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedPharmacies.Count == 0)
        {
            return;
        }

        await SaveLock.WaitAsync(cancellationToken);
        try
        {
            var placeIds = normalizedPharmacies
                .Select(x => x.PlaceId)
                .ToList();

            var existingItems = (await context.PharmacyLocationCaches
                    .Where(x => placeIds.Contains(x.PlaceId))
                    .ToListAsync(cancellationToken))
                .ToDictionary(x => x.PlaceId, StringComparer.OrdinalIgnoreCase);
            var updatedAtUtc = DateTime.UtcNow;

            foreach (var pharmacy in normalizedPharmacies)
            {
                if (!existingItems.TryGetValue(pharmacy.PlaceId, out var existing))
                {
                    existing = new PharmacyLocationCache
                    {
                        PlaceId = pharmacy.PlaceId
                    };

                    context.PharmacyLocationCaches.Add(existing);
                    existingItems.Add(existing.PlaceId, existing);
                }

                existing.Name = pharmacy.Name;
                existing.Address = pharmacy.Address;
                existing.Latitude = pharmacy.Latitude;
                existing.Longitude = pharmacy.Longitude;
                existing.Rating = pharmacy.Rating;
                existing.TotalRatings = pharmacy.TotalRatings;
                existing.IsOpenNow = pharmacy.IsOpenNow;
                existing.TypesJson = pharmacy.Types.Count == 0 ? null : JsonSerializer.Serialize(pharmacy.Types);
                existing.PhotoUrl = pharmacy.PhotoUrl;
                existing.GoogleMapsUrl = pharmacy.GoogleMapsUrl;
                existing.LastUpdatedUtc = updatedAtUtc;
            }

            await context.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            SaveLock.Release();
        }
    }

    public async Task<IReadOnlyList<PharmacyLocationResponse>> GetNearbyFromCacheAsync(
        double latitude,
        double longitude,
        int radius,
        CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddHours(-1);

        var cachedItems = await context.PharmacyLocationCaches
            .AsNoTracking()
            .Where(x => x.LastUpdatedUtc >= cutoff)
            .ToListAsync(cancellationToken);

        return cachedItems
            .Select(x => new PharmacyLocationResponse
            {
                PlaceId = x.PlaceId,
                Name = x.Name,
                Address = x.Address ?? string.Empty,
                Latitude = x.Latitude,
                Longitude = x.Longitude,
                Rating = x.Rating,
                TotalRatings = x.TotalRatings,
                IsOpenNow = x.IsOpenNow,
                Distance = DistanceHelper.CalculateDistanceMeters(latitude, longitude, x.Latitude, x.Longitude),
                Types = string.IsNullOrWhiteSpace(x.TypesJson)
                    ? []
                    : JsonSerializer.Deserialize<List<string>>(x.TypesJson) ?? [],
                PhotoUrl = x.PhotoUrl,
                GoogleMapsUrl = x.GoogleMapsUrl ?? string.Empty,
                LastUpdated = x.LastUpdatedUtc
            })
            .Where(x => x.Distance <= radius)
            .OrderBy(x => x.Distance)
            .ToList();
    }

    public async Task<PharmacyLocationResponse?> GetByPlaceIdAsync(string placeId, CancellationToken cancellationToken = default)
    {
        var item = await context.PharmacyLocationCaches
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PlaceId == placeId, cancellationToken);

        if (item is null)
        {
            return null;
        }

        return new PharmacyLocationResponse
        {
            PlaceId = item.PlaceId,
            Name = item.Name,
            Address = item.Address ?? string.Empty,
            Latitude = item.Latitude,
            Longitude = item.Longitude,
            Rating = item.Rating,
            TotalRatings = item.TotalRatings,
            IsOpenNow = item.IsOpenNow,
            Distance = 0,
            Types = string.IsNullOrWhiteSpace(item.TypesJson)
                ? []
                : JsonSerializer.Deserialize<List<string>>(item.TypesJson) ?? [],
            PhotoUrl = item.PhotoUrl,
            GoogleMapsUrl = item.GoogleMapsUrl ?? string.Empty,
            LastUpdated = item.LastUpdatedUtc
        };
    }

    public async Task ClearOldCacheAsync(TimeSpan olderThan, CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.Subtract(olderThan);

        var oldItems = await context.PharmacyLocationCaches
            .Where(x => x.LastUpdatedUtc < cutoff)
            .ToListAsync(cancellationToken);

        if (oldItems.Count == 0)
        {
            return;
        }

        context.PharmacyLocationCaches.RemoveRange(oldItems);
        await context.SaveChangesAsync(cancellationToken);
    }
}
