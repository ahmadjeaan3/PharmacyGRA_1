using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Locations;
using PharmacyProjectGRA.Application.Abstractions.Notifications;
using PharmacyProjectGRA.Application.Abstractions.Users;
using PharmacyProjectGRA.Application.DTOs.Locations;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class UserFeaturesService(
    PharmacyDbContext context,
    IGooglePlacesService googlePlacesService,
    INotificationService notificationService,
    IPharmacyLocationCacheService pharmacyLocationCacheService) : IUserFeaturesService
{
    public async Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users
            .AsNoTracking()
            .Include(x => x.MedicalProfile)
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");
        var searchHistoryCount = await context.SearchHistories.CountAsync(x => x.UserId == userId, cancellationToken);
        var ratingsCount = await context.Ratings.CountAsync(x => x.UserId == userId, cancellationToken);
        return MapProfile(user, searchHistoryCount, ratingsCount);
    }
    public async Task<UserMedicalProfileDto> GetMedicalProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users
            .AsNoTracking()
            .Include(x => x.MedicalProfile)
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");
        return MapMedicalProfile(user.Id, user.MedicalProfile);
    }
    public async Task<UserMedicalProfileDto> UpsertMedicalProfileAsync(
        Guid userId,
        UpdateUserMedicalProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await context.Users
            .Include(x => x.MedicalProfile)
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");
        var profile = user.MedicalProfile;
        if (profile is null)
        {
            profile = new UserMedicalProfile
            {
                UserId = userId
            };
            await context.UserMedicalProfiles.AddAsync(profile, cancellationToken);
            user.MedicalProfile = profile;
        }
        profile.DateOfBirth = request.DateOfBirth;
        profile.BloodType = NormalizeOptionalText(request.BloodType)?.ToUpperInvariant();
        profile.AllergiesSerialized = SerializeMedicalItems(request.Allergies);
        profile.ChronicConditionsSerialized = SerializeMedicalItems(request.ChronicConditions);
        profile.CurrentMedicationsSerialized = SerializeMedicalItems(request.CurrentMedications);
        profile.EmergencyContactName = NormalizeOptionalText(request.EmergencyContactName);
        profile.EmergencyContactPhoneNumber = NormalizeOptionalText(request.EmergencyContactPhoneNumber);
        profile.EmergencyNotes = NormalizeOptionalText(request.EmergencyNotes);
        profile.LastUpdatedAtUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        return MapMedicalProfile(userId, profile);
    }
    public async Task<UserHealthCardDto> GetHealthCardAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users
            .AsNoTracking()
            .Include(x => x.MedicalProfile)
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");
        return MapHealthCard(user, user.MedicalProfile);
    }
    public async Task<UserProfileDto> UpdateLocationAsync(Guid userId, UserLocationUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedUserAsync(userId, cancellationToken);
        UpdateUserLocation(user, request.Latitude, request.Longitude, request.AccuracyMeters, request.Source ?? UserLocationSources.BrowserGps);
        await context.SaveChangesAsync(cancellationToken);
        return await GetProfileAsync(userId, cancellationToken);
    }

    public async Task<UserDashboardDto> GetDashboardAsync(Guid userId, UserNearbyPharmaciesRequest request, CancellationToken cancellationToken = default)
    {
        var user = await GetTrackedUserAsync(userId, cancellationToken);
        var searchHistoryCount = await context.SearchHistories.CountAsync(x => x.UserId == userId, cancellationToken);
        var ratingsCount = await context.Ratings.CountAsync(x => x.UserId == userId, cancellationToken);
        var profile = MapProfile(user, searchHistoryCount, ratingsCount);

        UserLocationContextDto? locationContext = null;
        var canResolveLocation = (request.Latitude.HasValue && request.Longitude.HasValue) ||
                                 (user.CurrentLatitude.HasValue && user.CurrentLongitude.HasValue);

        if (canResolveLocation)
        {
            locationContext = await GetLocationContextAsync(userId, request, cancellationToken);
        }

        var recentSearches = await context.SearchHistories
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.SearchedAtUtc)
            .Take(5)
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

        var requestEntities = await context.MedicineRequests
            .AsNoTracking()
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.AppUser)
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.WorkingHours)
            .Include(x => x.Medicine)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var recentRequests = requestEntities
            .Take(5)
            .Select(MapUserMedicineRequestSummary)
            .ToList();

        var pendingRequestsCount = requestEntities.Count(x => x.Status == MedicineRequestStatuses.Pending);
        var activeRequestsCount = requestEntities.Count(x =>
            x.Status == MedicineRequestStatuses.Pending ||
            x.Status == MedicineRequestStatuses.Seen ||
            x.Status == MedicineRequestStatuses.Accepted);
        var completedRequestsCount = requestEntities.Count(x =>
            x.Status == MedicineRequestStatuses.Fulfilled ||
            x.Status == MedicineRequestStatuses.Rejected ||
            x.Status == MedicineRequestStatuses.Cancelled);

        return new UserDashboardDto
        {
            Profile = profile,
            LocationContext = locationContext,
            ActiveRequestsCount = activeRequestsCount,
            PendingRequestsCount = pendingRequestsCount,
            CompletedRequestsCount = completedRequestsCount,
            RecentSearchesCount = recentSearches.Count,
            OpenNearbyPharmaciesCount = locationContext?.MapMarkers.Count(x => x.IsOpenNow) ?? 0,
            RecentRequests = recentRequests,
            RecentSearches = recentSearches
        };
    }

    public async Task<UserLocationContextDto> GetLocationContextAsync(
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

        var registeredNearby = (await GetRegisteredNearbyInternalAsync(latitude, longitude, request.RadiusInMeters, request.Take, cancellationToken)).ToList();

        List<UserNearbyPharmacyMapItemDto> externalNearby = [];
        var usedExternalFallback = false;

        if (request.IncludeExternalFallback && registeredNearby.Count < request.Take)
        {
            var needed = Math.Max(1, Math.Max(request.ExternalTake, request.Take - registeredNearby.Count));
            externalNearby = (await GetExternalNearbyInternalAsync(latitude, longitude, request.RadiusInMeters, needed, cancellationToken)).ToList();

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
            .ThenByDescending(x => x.Pharmacy.IsOpenNow)
            .ThenByDescending(x => x.Pharmacy.IsLocationVerified)
            .ThenByDescending(x => x.Pharmacy.HasDeliveryService)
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

        var results = await GetRegisteredNearbyInternalAsync(latitude, longitude, request.RadiusInMeters, request.Take, cancellationToken);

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
            UpdateUserLocation(user, latitude.Value, longitude.Value, source: UserLocationSources.LiveRequest);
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
                .Select(MapInventoryItem)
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

    public async Task<UserMedicineRequestResultDto> CreateMedicineRequestAsync(
        Guid userId,
        Guid pharmacyId,
        CreateMedicineRequestToPharmacyRequest request,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await context.PharmacyProfiles
            .AsNoTracking()
            .Include(x => x.AppUser)
            .FirstOrDefaultAsync(x => x.Id == pharmacyId && x.IsApproved && x.AppUser.IsActive, cancellationToken)
            ?? throw new KeyNotFoundException("Pharmacy was not found.");

        var medicine = await context.Medicines
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.MedicineId, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine was not found.");

        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");

        var medicineRequest = new MedicineRequest
        {
            PharmacyProfileId = pharmacyId,
            UserId = userId,
            MedicineId = request.MedicineId,
            RequestedQuantity = request.RequestedQuantity,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            Status = MedicineRequestStatuses.Pending,
            StatusUpdatedAtUtc = DateTime.UtcNow
        };

        await context.MedicineRequests.AddAsync(medicineRequest, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        await SaveSearchHistoryAsync(
            userId,
            SearchHistoryTypes.MedicineRequest,
            $"{medicine.Name} -> {pharmacy.PharmacyName}",
            null,
            null,
            null,
            1,
            cancellationToken);

        await notificationService.CreateAsync(
            pharmacy.AppUserId,
            NotificationTypes.MedicineRequestCreated,
            "New medicine request",
            $"{user.FullName} requested {medicine.Name} from {pharmacy.PharmacyName}.",
            medicineRequest.Id,
            nameof(MedicineRequest),
            cancellationToken);

        return new UserMedicineRequestResultDto
        {
            RequestId = medicineRequest.Id,
            PharmacyId = pharmacyId,
            MedicineId = medicine.Id,
            PharmacyName = pharmacy.PharmacyName,
            MedicineName = medicine.Name,
            RequestedQuantity = request.RequestedQuantity,
            Status = medicineRequest.Status,
            Note = medicineRequest.Note,
            CreatedAtUtc = medicineRequest.CreatedAtUtc
        };
    }

    public async Task<IReadOnlyList<UserMedicineRequestSummaryDto>> GetMyMedicineRequestsAsync(
        Guid userId,
        UserMedicineRequestQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = context.MedicineRequests
            .AsNoTracking()
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.AppUser)
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.WorkingHours)
            .Include(x => x.Medicine)
            .Where(x => x.UserId == userId);

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query = query.Where(x => x.Status == request.Status);
        }

        var items = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(request.Take)
            .ToListAsync(cancellationToken);

        return items.Select(MapUserMedicineRequestSummary).ToList();
    }

    public async Task<UserMedicineRequestDetailsDto> GetMyMedicineRequestByIdAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default)
    {
        var request = await context.MedicineRequests
            .AsNoTracking()
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.AppUser)
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.WorkingHours)
            .Include(x => x.Medicine)
            .FirstOrDefaultAsync(x => x.Id == requestId && x.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine request was not found.");

        var inventoryItem = await context.InventoryItems
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PharmacyProfileId == request.PharmacyProfileId && x.MedicineId == request.MedicineId, cancellationToken);

        return MapUserMedicineRequestDetails(request, inventoryItem);
    }

    public async Task<UserMedicineRequestDetailsDto> CancelMedicineRequestAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default)
    {
        var medicineRequest = await context.MedicineRequests
            .Include(x => x.User)
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.AppUser)
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.WorkingHours)
            .Include(x => x.Medicine)
            .FirstOrDefaultAsync(x => x.Id == requestId && x.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine request was not found.");

        if (medicineRequest.Status is MedicineRequestStatuses.Rejected or MedicineRequestStatuses.Fulfilled or MedicineRequestStatuses.Cancelled)
        {
            throw new InvalidOperationException("This medicine request cannot be cancelled anymore.");
        }

        medicineRequest.Status = MedicineRequestStatuses.Cancelled;
        medicineRequest.StatusUpdatedAtUtc = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        await notificationService.CreateAsync(
            medicineRequest.PharmacyProfile.AppUserId,
            NotificationTypes.MedicineRequestCancelled,
            "Medicine request cancelled",
            $"{medicineRequest.User.FullName} cancelled the request for {medicineRequest.Medicine.Name}.",
            medicineRequest.Id,
            nameof(MedicineRequest),
            cancellationToken);

        var inventoryItem = await context.InventoryItems
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PharmacyProfileId == medicineRequest.PharmacyProfileId && x.MedicineId == medicineRequest.MedicineId, cancellationToken);

        return MapUserMedicineRequestDetails(medicineRequest, inventoryItem);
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
            .Include(x => x.MedicalProfile)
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
            .OrderBy(x => x.DistanceMeters)
            .ThenByDescending(x => x.IsOpenNow)
            .ThenByDescending(x => x.IsLocationVerified)
            .ThenByDescending(x => x.HasDeliveryService)
            .ThenBy(x => x.PharmacyName)
            .ToList();

        var results = mapped
            .Where(x => x.DistanceMeters <= normalizedRadius)
            .Take(normalizedTake)
            .ToList();

        return results.Count > 0 ? results : mapped.Take(normalizedTake).ToList();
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
            user.CurrentLocationSource = source.Trim();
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

    private static UserProfileDto MapProfile(AppUser user, int searchHistoryCount, int ratingsCount) =>
        new()
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            IsActive = user.IsActive,
            HasSavedLocation = user.CurrentLatitude.HasValue && user.CurrentLongitude.HasValue,
            CurrentLatitude = user.CurrentLatitude,
            CurrentLongitude = user.CurrentLongitude,
            CurrentLocationAccuracyMeters = user.CurrentLocationAccuracyMeters,
            CurrentLocationSource = string.IsNullOrWhiteSpace(user.CurrentLocationSource)
                ? UserLocationSources.Unknown
                : user.CurrentLocationSource,
            LastLocationUpdatedAtUtc = user.LastLocationUpdatedAtUtc,
            HasMedicalProfile = HasMedicalProfileData(user.MedicalProfile),
            HasEmergencyContact = HasEmergencyContact(user.MedicalProfile),
            SearchHistoryCount = searchHistoryCount,
            RatingsCount = ratingsCount
        };

    private static UserMedicalProfileDto MapMedicalProfile(Guid userId, UserMedicalProfile? profile) =>
        new()
        {
            UserId = userId,
            HasMedicalProfile = HasMedicalProfileData(profile),
            HasEmergencyContact = HasEmergencyContact(profile),
            DateOfBirth = profile?.DateOfBirth,
            BloodType = profile?.BloodType,
            Allergies = DeserializeMedicalItems(profile?.AllergiesSerialized),
            ChronicConditions = DeserializeMedicalItems(profile?.ChronicConditionsSerialized),
            CurrentMedications = DeserializeMedicalItems(profile?.CurrentMedicationsSerialized),
            EmergencyContactName = profile?.EmergencyContactName,
            EmergencyContactPhoneNumber = profile?.EmergencyContactPhoneNumber,
            EmergencyNotes = profile?.EmergencyNotes,
            LastUpdatedAtUtc = profile?.LastUpdatedAtUtc
        };
    private static UserHealthCardDto MapHealthCard(AppUser user, UserMedicalProfile? profile) =>
        new()
        {
            UserId = user.Id,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            DateOfBirth = profile?.DateOfBirth,
            BloodType = profile?.BloodType,
            Allergies = DeserializeMedicalItems(profile?.AllergiesSerialized),
            ChronicConditions = DeserializeMedicalItems(profile?.ChronicConditionsSerialized),
            CurrentMedications = DeserializeMedicalItems(profile?.CurrentMedicationsSerialized),
            EmergencyContactName = profile?.EmergencyContactName,
            EmergencyContactPhoneNumber = profile?.EmergencyContactPhoneNumber,
            EmergencyNotes = profile?.EmergencyNotes,
            LastUpdatedAtUtc = profile?.LastUpdatedAtUtc
        };
    private static bool HasMedicalProfileData(UserMedicalProfile? profile) =>
        profile is not null &&
        (
            profile.DateOfBirth.HasValue ||
            !string.IsNullOrWhiteSpace(profile.BloodType) ||
            !string.IsNullOrWhiteSpace(profile.AllergiesSerialized) ||
            !string.IsNullOrWhiteSpace(profile.ChronicConditionsSerialized) ||
            !string.IsNullOrWhiteSpace(profile.CurrentMedicationsSerialized) ||
            !string.IsNullOrWhiteSpace(profile.EmergencyContactName) ||
            !string.IsNullOrWhiteSpace(profile.EmergencyContactPhoneNumber) ||
            !string.IsNullOrWhiteSpace(profile.EmergencyNotes)
        );
    private static bool HasEmergencyContact(UserMedicalProfile? profile) =>
        profile is not null &&
        (
            !string.IsNullOrWhiteSpace(profile.EmergencyContactName) ||
            !string.IsNullOrWhiteSpace(profile.EmergencyContactPhoneNumber)
        );
    private static IReadOnlyList<string> DeserializeMedicalItems(string? serialized)
    {
        if (string.IsNullOrWhiteSpace(serialized))
        {
            return [];
        }
        return serialized
            .Split("||", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
    private static string? SerializeMedicalItems(IEnumerable<string>? items)
    {
        if (items is null)
        {
            return null;
        }
        var normalized = items
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return normalized.Count == 0 ? null : string.Join("||", normalized);
    }
    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static PharmacyInventoryItemDto MapInventoryItem(InventoryItem inventoryItem) =>
        new()
        {
            InventoryItemId = inventoryItem.Id,
            MedicineId = inventoryItem.MedicineId,
            MedicineName = inventoryItem.Medicine.Name,
            ScientificName = inventoryItem.Medicine.ScientificName,
            Manufacturer = inventoryItem.Medicine.Manufacturer,
            DosageForm = inventoryItem.Medicine.DosageForm,
            Capacity = inventoryItem.Medicine.Capacity,
            SellingPrice = inventoryItem.UnitPrice,
            Quantity = inventoryItem.Quantity,
            IsAvailable = inventoryItem.IsAvailable,
            ExpiryDateUtc = inventoryItem.ExpiryDateUtc,
            LowStockThreshold = inventoryItem.LowStockThreshold,
            LastRestockedAtUtc = inventoryItem.LastRestockedAtUtc,
            StockStatus = GetStockStatus(inventoryItem),
            DaysUntilExpiry = GetDaysUntilExpiry(inventoryItem.ExpiryDateUtc),
            RequiresPrescription = inventoryItem.Medicine.RequiresPrescription
        };

    private static string GetStockStatus(InventoryItem inventoryItem)
    {
        if (!inventoryItem.IsAvailable || inventoryItem.Quantity <= 0)
        {
            return InventoryStockStatuses.OutOfStock;
        }

        if (inventoryItem.LowStockThreshold > 0 && inventoryItem.Quantity <= inventoryItem.LowStockThreshold)
        {
            return InventoryStockStatuses.LowStock;
        }

        return InventoryStockStatuses.InStock;
    }

    private static int? GetDaysUntilExpiry(DateTime? expiryDateUtc)
    {
        if (!expiryDateUtc.HasValue)
        {
            return null;
        }

        return (expiryDateUtc.Value.Date - DateTime.UtcNow.Date).Days;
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
            StatusText = status.StatusText
        };
    }

    private static UserMedicineRequestSummaryDto MapUserMedicineRequestSummary(MedicineRequest request)
    {
        var status = PharmacyScheduleHelper.EvaluateOpenStatus(request.PharmacyProfile, DateTimeOffset.UtcNow);
        return new UserMedicineRequestSummaryDto
        {
            RequestId = request.Id,
            PharmacyId = request.PharmacyProfileId,
            MedicineId = request.MedicineId,
            PharmacyName = request.PharmacyProfile.PharmacyName,
            MedicineName = request.Medicine.Name,
            RequestedQuantity = request.RequestedQuantity,
            Status = request.Status,
            Note = request.Note,
            PharmacyResponseNote = request.PharmacyResponseNote,
            CreatedAtUtc = request.CreatedAtUtc,
            StatusUpdatedAtUtc = request.StatusUpdatedAtUtc,
            RespondedAtUtc = request.RespondedAtUtc,
            FulfilledAtUtc = request.FulfilledAtUtc,
            PharmacyPhoneNumber = request.PharmacyProfile.AppUser?.PhoneNumber,
            PharmacyIsOpenNow = status.IsOpenNow,
            PharmacyStatusText = status.StatusText
        };
    }

    private static UserMedicineRequestDetailsDto MapUserMedicineRequestDetails(MedicineRequest request, InventoryItem? inventoryItem)
    {
        var summary = MapUserMedicineRequestSummary(request);
        return new UserMedicineRequestDetailsDto
        {
            RequestId = summary.RequestId,
            PharmacyId = summary.PharmacyId,
            MedicineId = summary.MedicineId,
            PharmacyName = summary.PharmacyName,
            MedicineName = summary.MedicineName,
            RequestedQuantity = summary.RequestedQuantity,
            Status = summary.Status,
            Note = summary.Note,
            PharmacyResponseNote = summary.PharmacyResponseNote,
            CreatedAtUtc = summary.CreatedAtUtc,
            StatusUpdatedAtUtc = summary.StatusUpdatedAtUtc,
            RespondedAtUtc = summary.RespondedAtUtc,
            FulfilledAtUtc = summary.FulfilledAtUtc,
            PharmacyPhoneNumber = summary.PharmacyPhoneNumber,
            PharmacyIsOpenNow = summary.PharmacyIsOpenNow,
            PharmacyStatusText = summary.PharmacyStatusText,
            PharmacyCity = request.PharmacyProfile.City,
            PharmacyArea = request.PharmacyProfile.Area,
            PharmacyAddress = request.PharmacyProfile.Address,
            PharmacyLatitude = request.PharmacyProfile.Latitude,
            PharmacyLongitude = request.PharmacyProfile.Longitude,
            PharmacyGoogleMapsUrl = BuildGoogleMapsUrl(request.PharmacyProfile.ExternalPlaceId, request.PharmacyProfile.Latitude, request.PharmacyProfile.Longitude),
            IsMedicineCurrentlyAvailable = inventoryItem is not null && inventoryItem.IsAvailable && inventoryItem.Quantity > 0,
            CurrentInventoryQuantity = inventoryItem?.Quantity ?? 0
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








