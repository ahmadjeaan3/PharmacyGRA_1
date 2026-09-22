using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Application.Abstractions.Intelligence;
using PharmacyProjectGRA.Application.Abstractions.Locations;
using PharmacyProjectGRA.Application.Abstractions.Search;
using PharmacyProjectGRA.Application.DTOs.Intelligence;
using PharmacyProjectGRA.Application.DTOs.Locations;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Options;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class SearchService(
    PharmacyDbContext context,
    IGooglePlacesService googlePlacesService,
    IPharmacyLocationCacheService pharmacyLocationCacheService,
    IRankingService rankingService,
    IDrugSearchClient drugSearchClient,
    IOptions<DrugSearchServiceOptions> drugSearchOptions,
    ILogger<SearchService> logger) : ISearchService
{
    private readonly DrugSearchServiceOptions _drugSearchOptions = drugSearchOptions.Value;

    public async Task<UserLocationContextDto> GetLocationContextAsync(
        Guid userId,
        UserNearbyPharmaciesRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedUserAsync(userId, cancellationToken);
        var (latitude, longitude) = await ResolveLocationAsync(user, request.Latitude, request.Longitude, cancellationToken);

        var registeredNearby = (await GetRegisteredNearbyInternalAsync(
            latitude,
            longitude,
            request.RadiusInMeters,
            request.Take,
            request.SortBy,
            cancellationToken)).ToList();

        List<UserNearbyPharmacyMapItemDto> externalNearby = [];
        var usedExternalFallback = false;

        if (request.IncludeExternalFallback && registeredNearby.Count < request.Take)
        {
            var needed = Math.Max(1, Math.Max(request.ExternalTake, request.Take - registeredNearby.Count));
            try
            {
                externalNearby = (await GetExternalNearbyInternalAsync(
                    latitude,
                    longitude,
                    request.RadiusInMeters,
                    needed,
                    cancellationToken)).ToList();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                // Google Places enriches the local pharmacy directory; it must
                // never make the user's dashboard or map unavailable when the
                // provider rejects a key, reaches quota, or has an outage.
                logger.LogWarning(
                    exception,
                    "External pharmacy lookup failed; continuing with registered and cached pharmacies.");
                externalNearby = [];
            }

            if (externalNearby.Count > 0)
            {
                var registeredPlaceIds = registeredNearby
                    .Where(x => !string.IsNullOrWhiteSpace(x.ExternalPlaceId))
                    .Select(x => x.ExternalPlaceId!)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                externalNearby = externalNearby
                    .Where(x => string.IsNullOrWhiteSpace(x.ExternalPlaceId) || !registeredPlaceIds.Contains(x.ExternalPlaceId))
                    .Take(needed)
                    .ToList();

                usedExternalFallback = externalNearby.Count > 0;
            }
        }

        var mapMarkers = registeredNearby
            .Select(MapRegisteredPharmacyMarker)
            .Concat(externalNearby)
            .OrderBy(x => x.DistanceMeters)
            .ThenByDescending(x => x.IsOpenNow)
            .ToList();

        return new UserLocationContextDto
        {
            UserId = user.Id,
            HasSavedLocation = user.CurrentLatitude.HasValue && user.CurrentLongitude.HasValue,
            Latitude = latitude,
            Longitude = longitude,
            AccuracyMeters = user.CurrentLocationAccuracyMeters,
            LocationSource = string.IsNullOrWhiteSpace(user.CurrentLocationSource)
                ? UserLocationSources.Unknown
                : user.CurrentLocationSource,
            LastLocationUpdatedAtUtc = user.LastLocationUpdatedAtUtc,
            RadiusInMeters = request.RadiusInMeters,
            RegisteredCount = registeredNearby.Count,
            ExternalCount = externalNearby.Count,
            UsedExternalFallback = usedExternalFallback,
            RegisteredNearbyPharmacies = registeredNearby,
            ExternalNearbyPharmacies = externalNearby,
            MapMarkers = mapMarkers
        };
    }

    public async Task<IReadOnlyList<NearbyMedicineResultDto>> SearchMedicinesAsync(
        Guid userId,
        UserMedicineSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Medicine search started for {UserId}: {Query}", userId, request.Query);
        var user = await GetTrackedUserAsync(userId, cancellationToken);
        logger.LogInformation("Medicine search loaded user and location context.");
        var (latitude, longitude) = await ResolveLocationAsync(user, request.Latitude, request.Longitude, cancellationToken);
        var normalizedQuery = request.Query.Trim();
        var normalizedNameQuery = MedicineNameNormalizer.Normalize(normalizedQuery);
        var todayUtc = DateTime.UtcNow.Date;
        var aiResolution = await ResolveAiSearchTermsAsync(normalizedQuery, cancellationToken);
        var aiCanonicalName = aiResolution.CanonicalName;
        var aiExactNames = aiResolution.ExactNames;

        // Catalog imports can contain more than one row for the same commercial
        // medicine. One copy may carry the Arabic alias while a pharmacy inventory
        // row points to another copy. Resolve direct matches to their commercial
        // names first, then include every catalog row with the same name.
        var directlyMatchedMedicineNames = await context.Medicines
            .AsNoTracking()
            .Where(x => x.Name.Contains(normalizedQuery) ||
                        (x.ArabicName != null && x.ArabicName.Contains(normalizedQuery)) ||
                        (normalizedNameQuery.Length > 0 && x.ArabicNameNormalized != null &&
                         x.ArabicNameNormalized.Contains(normalizedNameQuery)) ||
                        (x.ScientificName != null && x.ScientificName.Contains(normalizedQuery)) ||
                        (x.ArabicScientificName != null && x.ArabicScientificName.Contains(normalizedQuery)) ||
                        (normalizedNameQuery.Length > 0 &&
                         x.Aliases.Any(alias => alias.NormalizedValue.Contains(normalizedNameQuery))) ||
                        (x.Manufacturer != null && x.Manufacturer.Contains(normalizedQuery)))
            .Select(x => x.Name)
            .Distinct()
            .OrderBy(x => x)
            .Take(100)
            .ToListAsync(cancellationToken);

        // Keep the inventory lookup intentionally flat. Loading the medicine,
        // pharmacy, ratings and working hours in one graph caused the user search
        // request to remain pending as the medicine catalogue grew.
        var inventoryItems = await context.InventoryItems
            .AsNoTracking()
            .Where(x =>
                x.IsAvailable &&
                x.Quantity > 0 &&
                (!x.ExpiryDateUtc.HasValue || x.ExpiryDateUtc.Value >= todayUtc) &&
                x.PharmacyProfile.Latitude.HasValue &&
                x.PharmacyProfile.Longitude.HasValue &&
                x.PharmacyProfile.IsApproved &&
                x.PharmacyProfile.AppUser.IsActive &&
                (directlyMatchedMedicineNames.Contains(x.Medicine.Name) ||
                  aiExactNames.Contains(x.Medicine.Name) ||
                  (aiCanonicalName != null && x.Medicine.Name.Contains(aiCanonicalName))))
            .Select(x => new
            {
                x.MedicineId,
                x.PharmacyProfileId,
                MedicineName = x.Medicine.Name,
                x.Medicine.ArabicName,
                x.Medicine.ScientificName,
                x.Medicine.ArabicScientificName,
                x.Medicine.Manufacturer,
                x.Medicine.DosageForm,
                x.Medicine.Capacity,
                x.Medicine.RequiresPrescription,
                QuantityAvailable = x.Quantity,
                SellingPrice = x.IsPriceVisibleToUsers ? (decimal?)x.UnitPrice : null
            })
            .ToListAsync(cancellationToken);
        logger.LogInformation("Medicine search inventory lookup returned {Count} rows.", inventoryItems.Count);

        var pharmacyIds = inventoryItems
            .Select(x => x.PharmacyProfileId)
            .Distinct()
            .ToList();

        var pharmacies = pharmacyIds.Count == 0
            ? new List<PharmacyProfile>()
            : await context.PharmacyProfiles
                .AsNoTracking()
                .AsSplitQuery()
                .Include(x => x.AppUser)
                .Include(x => x.Ratings)
                .Include(x => x.WorkingHours)
                .Where(x => pharmacyIds.Contains(x.Id))
                .ToListAsync(cancellationToken);
        logger.LogInformation("Medicine search pharmacy lookup returned {Count} rows.", pharmacies.Count);

        var pharmaciesById = pharmacies.ToDictionary(
            x => x.Id,
            x => MapPharmacySummary(x, latitude, longitude));

        var allMatchingResults = inventoryItems
            .Where(x => pharmaciesById.ContainsKey(x.PharmacyProfileId))
            .Select(x => new NearbyMedicineResultDto
            {
                MedicineId = x.MedicineId,
                MedicineName = x.MedicineName,
                ArabicMedicineName = x.ArabicName,
                MedicineDisplayName = x.ArabicName ?? x.MedicineName,
                ScientificName = x.ScientificName,
                ArabicScientificName = x.ArabicScientificName,
                Manufacturer = x.Manufacturer,
                DosageForm = x.DosageForm,
                Capacity = x.Capacity,
                RequiresPrescription = x.RequiresPrescription,
                IsAvailable = x.QuantityAvailable > 0,
                AvailabilityStatus = x.QuantityAvailable > 0 ? "InStock" : "OutOfStock",
                SellingPrice = x.SellingPrice,
                RequestedRadiusMeters = request.RadiusInMeters,
                Pharmacy = pharmaciesById[x.PharmacyProfileId]
            })
            .ToList();

        var resultsWithinRadius = allMatchingResults
            .Where(x => x.Pharmacy.DistanceMeters <= request.RadiusInMeters)
            .ToList();

        // A medicine may be available in the platform while every matching
        // pharmacy is outside the user's selected radius. Returning an empty
        // list in that case makes a valid inventory row look missing. Keep the
        // local radius strict when it has matches, otherwise return the nearest
        // platform matches with an explicit outside-radius marker so the UI can
        // explain the distance instead of silently hiding the medicine.
        var usedOutsideRadiusFallback = resultsWithinRadius.Count == 0 && allMatchingResults.Count > 0;
        var results = usedOutsideRadiusFallback
            ? allMatchingResults
            : resultsWithinRadius;

        foreach (var result in results)
        {
            result.IsOutsideSearchRadius = result.Pharmacy.DistanceMeters > request.RadiusInMeters;
        }

        var rankingRadius = usedOutsideRadiusFallback
            ? Math.Max(
                request.RadiusInMeters,
                (int)Math.Ceiling(results.Max(x => x.Pharmacy.DistanceMeters)))
            : request.RadiusInMeters;

        var rankedResults = rankingService.RankMedicineResults(
            results,
            request.SortBy,
            request.MaxResults,
            rankingRadius);

        await SaveSearchHistoryAsync(
            userId,
            SearchHistoryTypes.MedicineSearch,
            normalizedQuery,
            latitude,
            longitude,
            request.RadiusInMeters,
            rankedResults.Count,
            cancellationToken);
        logger.LogInformation("Medicine search completed with {Count} results.", rankedResults.Count);

        return rankedResults;
    }

    public async Task<DrugSearchResponseDto?> GetMedicineSearchSuggestionsAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        if (!_drugSearchOptions.Enabled || string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        var response = await drugSearchClient.SearchAsync(
            query.Trim(),
            Math.Clamp(_drugSearchOptions.CandidateLimit, 1, 10),
            cancellationToken);

        if (response is null)
        {
            return null;
        }

        var minimumScore = string.Equals(response.Status, "exact", StringComparison.OrdinalIgnoreCase)
            ? _drugSearchOptions.MinimumMatchScore
            : _drugSearchOptions.MinimumSuggestionScore;

        response.Matches = response.Matches
            .Where(x => x.Score >= minimumScore && IsUsableAiMedicineName(x.Name))
            .OrderByDescending(x => x.Score)
            .Take(_drugSearchOptions.CandidateLimit)
            .ToList();
        response.KeyboardMatches = response.KeyboardMatches
            .Where(x => x.Score >= minimumScore && IsUsableAiMedicineName(x.Name))
            .OrderByDescending(x => x.Score)
            .Take(_drugSearchOptions.CandidateLimit)
            .ToList();

        return response;
    }

    private async Task<AiDrugSearchResolution> ResolveAiSearchTermsAsync(
        string query,
        CancellationToken cancellationToken)
    {
        if (!_drugSearchOptions.Enabled)
        {
            return AiDrugSearchResolution.Empty;
        }

        var response = await drugSearchClient.SearchAsync(
            query,
            _drugSearchOptions.CandidateLimit,
            cancellationToken);

        if (response is null || string.Equals(response.Status, "no_match", StringComparison.OrdinalIgnoreCase))
        {
            return AiDrugSearchResolution.Empty;
        }

        var sourceMatches = string.Equals(response.Status, "keyboard_mismatch", StringComparison.OrdinalIgnoreCase)
            ? response.KeyboardMatches
            : response.Matches;
        var minimumScore = response.Status.Contains("suggestion", StringComparison.OrdinalIgnoreCase)
            ? _drugSearchOptions.MinimumSuggestionScore
            : _drugSearchOptions.MinimumMatchScore;

        var acceptedMatches = sourceMatches
            .Where(x => x.Score >= minimumScore && IsUsableAiMedicineName(x.Name))
            .OrderByDescending(x => x.Score)
            .Take(_drugSearchOptions.CandidateLimit)
            .ToList();

        if (acceptedMatches.Count == 0)
        {
            logger.LogInformation(
                "Drug AI result for {Query} was ignored because no candidate met the confidence threshold.",
                query);
            return AiDrugSearchResolution.Empty;
        }

        var exactNames = acceptedMatches
            .SelectMany(x => x.Variants.Append(x.Name))
            .Where(x => !string.IsNullOrWhiteSpace(x) && x.Length <= 200)
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(30)
            .ToList();

        var primary = acceptedMatches[0];
        logger.LogInformation(
            "Drug AI resolved {Query} to {MedicineName} with score {Score} and status {Status}.",
            query,
            primary.Name,
            primary.Score,
            response.Status);

        return new AiDrugSearchResolution(primary.Name.Trim(), exactNames);
    }

    private static bool IsUsableAiMedicineName(string? value)
    {
        var normalized = value?.Trim();
        return normalized is { Length: >= 2 } && normalized.Any(char.IsLetterOrDigit);
    }

    private sealed record AiDrugSearchResolution(string? CanonicalName, IReadOnlyList<string> ExactNames)
    {
        public static AiDrugSearchResolution Empty { get; } = new(null, []);
    }

    public async Task<IReadOnlyList<UserPharmacySummaryDto>> GetNearestPharmaciesAsync(
        Guid userId,
        UserNearbyPharmaciesRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedUserAsync(userId, cancellationToken);
        var (latitude, longitude) = await ResolveLocationAsync(user, request.Latitude, request.Longitude, cancellationToken);

        var results = await GetRegisteredNearbyInternalAsync(
            latitude,
            longitude,
            request.RadiusInMeters,
            request.Take,
            request.SortBy,
            cancellationToken);

        await SaveSearchHistoryAsync(
            userId,
            SearchHistoryTypes.NearestPharmacies,
            "nearest pharmacies",
            latitude,
            longitude,
            request.RadiusInMeters,
            results.Count,
            cancellationToken);

        return results;
    }

    private async Task<AppUser> GetTrackedUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await context.Users
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");
    }

    private async Task<(double Latitude, double Longitude)> ResolveLocationAsync(
        AppUser user,
        double? latitude,
        double? longitude,
        CancellationToken cancellationToken)
    {
        if (latitude.HasValue && longitude.HasValue)
        {
            UpdateUserLocation(user, latitude.Value, longitude.Value, source: UserLocationSources.LiveRequest);
            await context.SaveChangesAsync(cancellationToken);
            return (latitude.Value, longitude.Value);
        }

        if (user.CurrentLatitude.HasValue && user.CurrentLongitude.HasValue)
        {
            return (user.CurrentLatitude.Value, user.CurrentLongitude.Value);
        }

        throw new InvalidOperationException("User location is required. Send latitude and longitude or update the saved location first.");
    }

    private async Task<IReadOnlyList<UserPharmacySummaryDto>> GetRegisteredNearbyInternalAsync(
        double latitude,
        double longitude,
        int radiusInMeters,
        int take,
        string sortBy,
        CancellationToken cancellationToken)
    {
        var normalizedTake = take < 1 ? 3 : Math.Min(take, 50);
        var normalizedRadius = radiusInMeters < 100 ? 5000 : radiusInMeters;

        var pharmacies = await context.PharmacyProfiles
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x.Ratings)
            .Include(x => x.WorkingHours)
            .Where(x => x.IsApproved && x.AppUser.IsActive && x.Latitude.HasValue && x.Longitude.HasValue)
            .ToListAsync(cancellationToken);

        var mapped = pharmacies
            .Select(x => MapPharmacySummary(x, latitude, longitude))
            .ToList();

        var withinRadius = mapped
            .Where(x => x.DistanceMeters <= normalizedRadius)
            .ToList();

        // Location-context results must honor the requested radius. Returning
        // distant registered pharmacies here prevents the external fallback
        // from running and can produce a route hundreds of kilometres away.
        return rankingService.RankPharmacies(
            withinRadius,
            sortBy,
            normalizedTake,
            normalizedRadius);
    }

    private async Task<IReadOnlyList<UserNearbyPharmacyMapItemDto>> GetExternalNearbyInternalAsync(
        double latitude,
        double longitude,
        int radiusInMeters,
        int take,
        CancellationToken cancellationToken)
    {
        var normalizedTake = take < 1 ? 3 : Math.Min(take, 20);
        var normalizedRadius = radiusInMeters < 100 ? 5000 : radiusInMeters;

        var cached = await pharmacyLocationCacheService.GetNearbyFromCacheAsync(latitude, longitude, normalizedRadius, cancellationToken);
        IReadOnlyList<PharmacyLocationResponse> source = cached;

        if (source.Count < normalizedTake)
        {
            var googleResults = await googlePlacesService.SearchNearbyAsync(latitude, longitude, normalizedRadius, cancellationToken);
            if (googleResults.Count > 0)
            {
                await pharmacyLocationCacheService.SaveAsync(googleResults, cancellationToken);
                source = googleResults;
            }
        }

        return source
            .OrderBy(x => x.Distance)
            .ThenByDescending(x => x.IsOpenNow)
            .ThenByDescending(x => x.Rating)
            .Take(normalizedTake)
            .Select(MapExternalPharmacyMarker)
            .ToList();
    }

    private static void UpdateUserLocation(
        AppUser user,
        double latitude,
        double longitude,
        double? accuracyMeters = null,
        string? source = null)
    {
        user.CurrentLatitude = latitude;
        user.CurrentLongitude = longitude;

        if (accuracyMeters.HasValue)
        {
            user.CurrentLocationAccuracyMeters = accuracyMeters;
        }

        if (!string.IsNullOrWhiteSpace(source))
        {
            user.CurrentLocationSource = UserLocationSources.NormalizeOrDefault(
                source,
                user.CurrentLocationSource ?? UserLocationSources.Unknown);
        }
        else if (string.IsNullOrWhiteSpace(user.CurrentLocationSource))
        {
            user.CurrentLocationSource = UserLocationSources.Unknown;
        }

        user.LastLocationUpdatedAtUtc = DateTime.UtcNow;
    }

    private async Task SaveSearchHistoryAsync(
        Guid userId,
        string searchType,
        string query,
        double? latitude,
        double? longitude,
        int? radiusInMeters,
        int resultCount,
        CancellationToken cancellationToken)
    {
        var history = new SearchHistory
        {
            UserId = userId,
            SearchType = searchType,
            Query = query,
            Latitude = latitude,
            Longitude = longitude,
            RadiusInMeters = radiusInMeters,
            ResultCount = resultCount,
            SearchedAtUtc = DateTime.UtcNow
        };

        await context.SearchHistories.AddAsync(history, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static UserPharmacySummaryDto MapPharmacySummary(PharmacyProfile pharmacy, double? userLatitude, double? userLongitude)
    {
        var ratingsCount = pharmacy.Ratings.Count;
        var averageRating = ratingsCount == 0 ? 0 : Math.Round(pharmacy.Ratings.Average(x => x.Score), 2);
        var status = PharmacyScheduleHelper.EvaluateOpenStatus(pharmacy, DateTimeOffset.UtcNow);

        var distanceMeters = 0d;
        if (userLatitude.HasValue && userLongitude.HasValue && pharmacy.Latitude.HasValue && pharmacy.Longitude.HasValue)
        {
            distanceMeters = DistanceHelper.CalculateDistanceMeters(
                userLatitude.Value,
                userLongitude.Value,
                pharmacy.Latitude.Value,
                pharmacy.Longitude.Value);
        }

        return new UserPharmacySummaryDto
        {
            PharmacyId = pharmacy.Id,
            PharmacyName = pharmacy.PharmacyName,
            City = pharmacy.City,
            Area = pharmacy.Area,
            Address = pharmacy.Address,
            PhoneNumber = pharmacy.AppUser?.PhoneNumber,
            Description = pharmacy.Description,
            Latitude = pharmacy.Latitude,
            Longitude = pharmacy.Longitude,
            ExternalPlaceId = pharmacy.ExternalPlaceId,
            LocationGoogleMapsUrl = BuildGoogleMapsUrl(pharmacy.ExternalPlaceId, pharmacy.Latitude, pharmacy.Longitude),
            DistanceMeters = distanceMeters,
            AverageRating = averageRating,
            RatingsCount = ratingsCount,
            HasDeliveryService = pharmacy.HasDeliveryService,
            IsLocationVerified = pharmacy.IsLocationVerified,
            IsApproved = pharmacy.IsApproved,
            IsOpenNow = status.IsOpenNow,
            StatusText = status.StatusText,
            RankingScore = 0
        };
    }

    private static UserNearbyPharmacyMapItemDto MapRegisteredPharmacyMarker(UserPharmacySummaryDto pharmacy) =>
        new()
        {
            MarkerId = $"registered:{pharmacy.PharmacyId}",
            Source = "Registered",
            PharmacyId = pharmacy.PharmacyId,
            ExternalPlaceId = pharmacy.ExternalPlaceId,
            Name = pharmacy.PharmacyName,
            Address = pharmacy.Address,
            PhoneNumber = pharmacy.PhoneNumber,
            Latitude = pharmacy.Latitude ?? 0,
            Longitude = pharmacy.Longitude ?? 0,
            DistanceMeters = pharmacy.DistanceMeters,
            IsOpenNow = pharmacy.IsOpenNow,
            StatusText = pharmacy.StatusText,
            AverageRating = pharmacy.AverageRating,
            RatingsCount = pharmacy.RatingsCount,
            HasDeliveryService = pharmacy.HasDeliveryService,
            IsLocationVerified = pharmacy.IsLocationVerified,
            GoogleMapsUrl = pharmacy.LocationGoogleMapsUrl
        };

    private static UserNearbyPharmacyMapItemDto MapExternalPharmacyMarker(PharmacyLocationResponse pharmacy) =>
        new()
        {
            MarkerId = $"external:{pharmacy.PlaceId}",
            Source = "External",
            ExternalPlaceId = pharmacy.PlaceId,
            Name = pharmacy.Name,
            Address = pharmacy.Address,
            Latitude = pharmacy.Latitude,
            Longitude = pharmacy.Longitude,
            DistanceMeters = pharmacy.Distance,
            IsOpenNow = pharmacy.IsOpenNow,
            StatusText = pharmacy.IsOpenNow ? "Open now" : "Closed now",
            AverageRating = pharmacy.Rating,
            RatingsCount = pharmacy.TotalRatings,
            HasDeliveryService = false,
            IsLocationVerified = true,
            GoogleMapsUrl = string.IsNullOrWhiteSpace(pharmacy.GoogleMapsUrl)
                ? BuildGoogleMapsUrl(pharmacy.PlaceId, pharmacy.Latitude, pharmacy.Longitude)
                : pharmacy.GoogleMapsUrl
        };

    private static string? BuildGoogleMapsUrl(string? externalPlaceId, double? latitude, double? longitude)
    {
        if (!string.IsNullOrWhiteSpace(externalPlaceId))
        {
            return $"https://www.google.com/maps/place/?q=place_id:{externalPlaceId}";
        }

        if (latitude.HasValue && longitude.HasValue)
        {
            return $"https://www.google.com/maps/search/?api=1&query={latitude.Value.ToString(CultureInfo.InvariantCulture)},{longitude.Value.ToString(CultureInfo.InvariantCulture)}";
        }

        return null;
    }
}


