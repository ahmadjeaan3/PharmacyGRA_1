using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Users;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class UserFeaturesService(PharmacyDbContext context) : IUserFeaturesService
{
    public async Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");

        return new UserProfileDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            IsActive = user.IsActive,
            CurrentLatitude = user.CurrentLatitude,
            CurrentLongitude = user.CurrentLongitude,
            LastLocationUpdatedAtUtc = user.LastLocationUpdatedAtUtc,
            SearchHistoryCount = await context.SearchHistories.CountAsync(x => x.UserId == userId, cancellationToken),
            RatingsCount = await context.Ratings.CountAsync(x => x.UserId == userId, cancellationToken)
        };
    }

    public async Task<UserProfileDto> UpdateLocationAsync(Guid userId, UserLocationUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedUserAsync(userId, cancellationToken);
        UpdateUserLocation(user, request.Latitude, request.Longitude);
        await context.SaveChangesAsync(cancellationToken);
        return await GetProfileAsync(userId, cancellationToken);
    }

    public async Task<IReadOnlyList<NearbyMedicineResultDto>> SearchMedicinesAsync(
        Guid userId,
        UserMedicineSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedUserAsync(userId, cancellationToken);
        var (latitude, longitude) = await ResolveLocationAsync(
            user,
            request.Latitude,
            request.Longitude,
            cancellationToken);

        var normalizedQuery = request.Query.Trim();

        var inventoryItems = await context.InventoryItems
            .AsNoTracking()
            .Include(x => x.Medicine)
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.AppUser)
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.Ratings)
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.WorkingHours)
            .Where(x =>
                x.IsAvailable &&
                x.Quantity > 0 &&
                x.PharmacyProfile.Latitude.HasValue &&
                x.PharmacyProfile.Longitude.HasValue &&
                x.PharmacyProfile.IsApproved &&
                x.PharmacyProfile.AppUser.IsActive &&
                (x.Medicine.Name.Contains(normalizedQuery) ||
                 (x.Medicine.ScientificName != null && x.Medicine.ScientificName.Contains(normalizedQuery)) ||
                 (x.Medicine.Manufacturer != null && x.Medicine.Manufacturer.Contains(normalizedQuery))))
            .ToListAsync(cancellationToken);

        var results = inventoryItems
            .Select(x =>
            {
                var pharmacy = MapPharmacySummary(x.PharmacyProfile, latitude, longitude);
                return new NearbyMedicineResultDto
                {
                    MedicineId = x.MedicineId,
                    MedicineName = x.Medicine.Name,
                    ScientificName = x.Medicine.ScientificName,
                    Manufacturer = x.Medicine.Manufacturer,
                    DosageForm = x.Medicine.DosageForm,
                    Capacity = x.Medicine.Capacity,
                    RequiresPrescription = x.Medicine.RequiresPrescription,
                    QuantityAvailable = x.Quantity,
                    SellingPrice = x.UnitPrice,
                    Pharmacy = pharmacy
                };
            })
            .Where(x => x.Pharmacy.DistanceMeters <= request.RadiusInMeters)
            .OrderBy(x => x.Pharmacy.DistanceMeters)
            .ThenBy(x => x.MedicineName)
            .Take(request.MaxResults)
            .ToList();

        await SaveSearchHistoryAsync(
            userId,
            SearchHistoryTypes.MedicineSearch,
            normalizedQuery,
            latitude,
            longitude,
            request.RadiusInMeters,
            results.Count,
            cancellationToken);

        return results;
    }

    public async Task<IReadOnlyList<UserPharmacySummaryDto>> GetNearestPharmaciesAsync(
        Guid userId,
        UserNearbyPharmaciesRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedUserAsync(userId, cancellationToken);
        var (latitude, longitude) = await ResolveLocationAsync(
            user,
            request.Latitude,
            request.Longitude,
            cancellationToken);

        var pharmacies = await context.PharmacyProfiles
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x.Ratings)
            .Include(x => x.WorkingHours)
            .Where(x => x.IsApproved && x.AppUser.IsActive && x.Latitude.HasValue && x.Longitude.HasValue)
            .ToListAsync(cancellationToken);

        var mapped = pharmacies
            .Select(x => MapPharmacySummary(x, latitude, longitude))
            .OrderBy(x => x.DistanceMeters)
            .ThenBy(x => x.PharmacyName)
            .ToList();

        var results = mapped
            .Where(x => x.DistanceMeters <= request.RadiusInMeters)
            .Take(request.Take)
            .ToList();

        if (results.Count == 0)
        {
            results = mapped.Take(request.Take).ToList();
        }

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

    public async Task<UserPharmacyDetailsDto?> GetPharmacyDetailsAsync(
        Guid userId,
        Guid pharmacyId,
        double? latitude,
        double? longitude,
        CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedUserAsync(userId, cancellationToken);
        var pharmacy = await context.PharmacyProfiles
            .AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x.Ratings)
            .Include(x => x.WorkingHours)
            .Include(x => x.InventoryItems)
                .ThenInclude(x => x.Medicine)
            .FirstOrDefaultAsync(x => x.Id == pharmacyId && x.IsApproved && x.AppUser.IsActive, cancellationToken);

        if (pharmacy is null)
        {
            return null;
        }

        double? resolvedLatitude = null;
        double? resolvedLongitude = null;

        if (latitude.HasValue && longitude.HasValue)
        {
            UpdateUserLocation(user, latitude.Value, longitude.Value);
            await context.SaveChangesAsync(cancellationToken);
            resolvedLatitude = latitude.Value;
            resolvedLongitude = longitude.Value;
        }
        else if (user.CurrentLatitude.HasValue && user.CurrentLongitude.HasValue)
        {
            resolvedLatitude = user.CurrentLatitude.Value;
            resolvedLongitude = user.CurrentLongitude.Value;
        }

        await SaveSearchHistoryAsync(
            userId,
            SearchHistoryTypes.PharmacyDetails,
            pharmacy.PharmacyName,
            resolvedLatitude,
            resolvedLongitude,
            null,
            1,
            cancellationToken);

        var currentUserRating = pharmacy.Ratings.FirstOrDefault(x => x.UserId == userId);

        return new UserPharmacyDetailsDto
        {
            Pharmacy = MapPharmacySummary(pharmacy, resolvedLatitude, resolvedLongitude),
            WorkingHours = pharmacy.WorkingHours
                .OrderBy(x => x.DayOfWeek)
                .ThenBy(x => x.OpenTime)
                .Select(x => new WorkingHourDto
                {
                    DayOfWeek = x.DayOfWeek,
                    OpenTime = x.OpenTime,
                    CloseTime = x.CloseTime,
                    IsClosed = x.IsClosed
                })
                .ToList(),
            AvailableMedicines = pharmacy.InventoryItems
                .Where(x => x.IsAvailable && x.Quantity > 0)
                .OrderBy(x => x.Medicine.Name)
                .Select(x => new PharmacyInventoryItemDto
                {
                    InventoryItemId = x.Id,
                    MedicineId = x.MedicineId,
                    MedicineName = x.Medicine.Name,
                    ScientificName = x.Medicine.ScientificName,
                    Manufacturer = x.Medicine.Manufacturer,
                    DosageForm = x.Medicine.DosageForm,
                    Capacity = x.Medicine.Capacity,
                    SellingPrice = x.UnitPrice,
                    Quantity = x.Quantity,
                    IsAvailable = x.IsAvailable,
                    ExpiryDateUtc = x.ExpiryDateUtc,
                    RequiresPrescription = x.Medicine.RequiresPrescription
                })
                .ToList(),
            AvailableMedicinesCount = pharmacy.InventoryItems.Count(x => x.IsAvailable && x.Quantity > 0),
            TotalInventoryItems = pharmacy.InventoryItems.Count,
            CurrentUserRating = currentUserRating?.Score,
            CurrentUserComment = currentUserRating?.Comment
        };
    }

    public async Task<PharmacyRatingResultDto> RatePharmacyAsync(
        Guid userId,
        Guid pharmacyId,
        RatePharmacyRequest request,
        CancellationToken cancellationToken = default)
    {
        var pharmacyExists = await context.PharmacyProfiles.AnyAsync(x => x.Id == pharmacyId, cancellationToken);
        if (!pharmacyExists)
        {
            throw new KeyNotFoundException("Pharmacy was not found.");
        }

        var rating = await context.Ratings
            .FirstOrDefaultAsync(x => x.PharmacyProfileId == pharmacyId && x.UserId == userId, cancellationToken);

        if (rating is null)
        {
            rating = new Rating
            {
                PharmacyProfileId = pharmacyId,
                UserId = userId
            };

            await context.Ratings.AddAsync(rating, cancellationToken);
        }

        rating.Score = request.Score;
        rating.Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();

        await context.SaveChangesAsync(cancellationToken);

        var ratings = await context.Ratings
            .AsNoTracking()
            .Where(x => x.PharmacyProfileId == pharmacyId)
            .ToListAsync(cancellationToken);

        return new PharmacyRatingResultDto
        {
            PharmacyId = pharmacyId,
            UserScore = rating.Score,
            UserComment = rating.Comment,
            AverageRating = ratings.Count == 0 ? 0 : Math.Round(ratings.Average(x => x.Score), 2),
            RatingsCount = ratings.Count
        };
    }

    public async Task<IReadOnlyList<UserSearchHistoryDto>> GetSearchHistoryAsync(Guid userId, int take, CancellationToken cancellationToken = default)
    {
        var normalizedTake = take < 1 ? 20 : Math.Min(take, 100);

        return await context.SearchHistories
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.SearchedAtUtc)
            .Take(normalizedTake)
            .Select(x => new UserSearchHistoryDto
            {
                Id = x.Id,
                SearchType = x.SearchType,
                Query = x.Query,
                Latitude = x.Latitude,
                Longitude = x.Longitude,
                RadiusInMeters = x.RadiusInMeters,
                ResultCount = x.ResultCount,
                SearchedAtUtc = x.SearchedAtUtc
            })
            .ToListAsync(cancellationToken);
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
            UpdateUserLocation(user, latitude.Value, longitude.Value);
            await context.SaveChangesAsync(cancellationToken);
            return (latitude.Value, longitude.Value);
        }

        if (user.CurrentLatitude.HasValue && user.CurrentLongitude.HasValue)
        {
            return (user.CurrentLatitude.Value, user.CurrentLongitude.Value);
        }

        throw new InvalidOperationException("User location is required. Send latitude and longitude or update the saved location first.");
    }

    private static void UpdateUserLocation(AppUser user, double latitude, double longitude)
    {
        user.CurrentLatitude = latitude;
        user.CurrentLongitude = longitude;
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
            DistanceMeters = distanceMeters,
            AverageRating = averageRating,
            RatingsCount = ratingsCount,
            IsApproved = pharmacy.IsApproved,
            IsOpenNow = status.IsOpenNow,
            StatusText = status.StatusText
        };
    }
}
