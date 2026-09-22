using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Locations;
using PharmacyProjectGRA.Application.Abstractions.Notifications;
using PharmacyProjectGRA.Application.Abstractions.Search;
using PharmacyProjectGRA.Application.Abstractions.Users;
using PharmacyProjectGRA.Application.DTOs.Locations;
using PharmacyProjectGRA.Application.DTOs.Intelligence;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Domain.Services;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class UserFeaturesService(
    PharmacyDbContext context,
    IGooglePlacesService googlePlacesService,
    INotificationService notificationService,
    IPharmacyLocationCacheService pharmacyLocationCacheService,
    IRoutingService routingService,
    ISearchService searchService) : IUserFeaturesService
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
        profile.AllergiesSerialized = SerializeMedicalItems(request.Allergies ?? []);
        profile.ChronicConditionsSerialized = SerializeMedicalItems(request.ChronicConditions ?? []);
        profile.CurrentMedicationsSerialized = SerializeMedicalItems(request.CurrentMedications ?? []);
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
            .Include(x => x.SuggestedAlternativeMedicine)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var recentRequests = requestEntities
            .Take(5)
            .Select(MapUserMedicineRequestSummary)
            .ToList();

        var pendingRequestsCount = requestEntities.Count(x => x.Status == MedicineRequestStatuses.Pending);
        var activeRequestsCount = requestEntities.Count(x => MedicineRequestWorkflow.IsActiveStatus(x.Status));
        var completedRequestsCount = requestEntities.Count(x => MedicineRequestWorkflow.IsFinalStatus(x.Status));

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
        return await searchService.GetLocationContextAsync(userId, request, cancellationToken);
    }

    public async Task<UserNearestPharmacyRouteDto> GetNearestPharmacyRouteAsync(
        Guid userId,
        UserNearestPharmacyRouteRequest request,
        CancellationToken cancellationToken = default)
    {
        UserNearbyPharmacyMapItemDto nearestPharmacy;
        double originLatitude;
        double originLongitude;

        if (request.PharmacyId.HasValue)
        {
            var user = await GetTrackedUserAsync(userId, cancellationToken);
            (originLatitude, originLongitude) = await ResolveLocationAsync(
                user,
                request.Latitude,
                request.Longitude,
                cancellationToken);

            var pharmacy = await context.PharmacyProfiles
                .AsNoTracking()
                .Include(x => x.AppUser)
                .Include(x => x.Ratings)
                .Include(x => x.WorkingHours)
                .FirstOrDefaultAsync(
                    x => x.Id == request.PharmacyId.Value &&
                         x.IsApproved &&
                         x.AppUser.IsActive &&
                         x.Latitude.HasValue &&
                         x.Longitude.HasValue,
                    cancellationToken)
                ?? throw new KeyNotFoundException("Pharmacy location was not found.");

            nearestPharmacy = MapRegisteredPharmacyMarker(
                MapPharmacySummary(pharmacy, originLatitude, originLongitude));
        }
        else
        {
            var locationContext = await searchService.GetLocationContextAsync(
                userId,
                new UserNearbyPharmaciesRequest
                {
                    Latitude = request.Latitude,
                    Longitude = request.Longitude,
                    RadiusInMeters = request.RadiusInMeters,
                    Take = 3,
                    ExternalTake = 3,
                    // Keep routing on registered platform pharmacies. Their stock
                    // is verifiable and the free OSM/OSRM path needs no API key.
                    IncludeExternalFallback = false,
                    SortBy = SearchSortByOptions.Distance
                },
                cancellationToken);

            originLatitude = locationContext.Latitude;
            originLongitude = locationContext.Longitude;
            nearestPharmacy = locationContext.MapMarkers.FirstOrDefault()
                ?? throw new InvalidOperationException("No nearby pharmacies were found.");
        }

        var route = await routingService.GetDrivingRouteAsync(
            originLatitude,
            originLongitude,
            nearestPharmacy.Latitude,
            nearestPharmacy.Longitude,
            cancellationToken);

        return new UserNearestPharmacyRouteDto
        {
            OriginLatitude = originLatitude,
            OriginLongitude = originLongitude,
            Pharmacy = nearestPharmacy,
            RouteAvailable = route is not null,
            DistanceMeters = route?.DistanceMeters ?? nearestPharmacy.DistanceMeters,
            DurationSeconds = route?.DurationSeconds,
            Path = route?.Coordinates ?? [],
            DirectionsUrl = BuildDirectionsUrl(
                originLatitude,
                originLongitude,
                nearestPharmacy.Latitude,
                nearestPharmacy.Longitude)
        };
    }

    public async Task<IReadOnlyList<NearbyMedicineResultDto>> SearchMedicinesAsync(
        Guid userId,
        UserMedicineSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        return await searchService.SearchMedicinesAsync(userId, request, cancellationToken);
    }

    public Task<DrugSearchResponseDto?> GetMedicineSearchSuggestionsAsync(
        string query,
        CancellationToken cancellationToken = default) =>
        searchService.GetMedicineSearchSuggestionsAsync(query, cancellationToken);

    public async Task<IReadOnlyList<PopularMedicineDto>> GetPopularMedicinesAsync(
        int take,
        CancellationToken cancellationToken = default)
    {
        var normalizedTake = take < 1 ? 5 : Math.Min(take, 20);

        // نأخذ أكثر عبارات البحث عن الأدوية تكراراً على مستوى المنصة.
        // نأخذ عدداً أكبر أولاً لأن أكثر من عبارة قد تشير إلى نفس الدواء
        // (الاسم العربي / الإنكليزي / العلمي).
        var popularQueries = await context.SearchHistories
            .AsNoTracking()
            .Where(x =>
                x.SearchType == SearchHistoryTypes.MedicineSearch &&
                x.Query != null &&
                x.Query.Trim() != string.Empty)
            .GroupBy(x => x.Query!.Trim())
            .Select(group => new
            {
                Query = group.Key,
                SearchCount = group.Count(),
                LastSearchedAtUtc = group.Max(x => x.SearchedAtUtc)
            })
            .OrderByDescending(x => x.SearchCount)
            .ThenByDescending(x => x.LastSearchedAtUtc)
            .Take(Math.Max(normalizedTake * 10, 50))
            .ToListAsync(cancellationToken);

        if (popularQueries.Count == 0)
        {
            return [];
        }

        // نحمّل دليل الأدوية ثم نطابق عبارة البحث مع الأسماء الموجودة فعلياً.
        var medicines = await context.Medicines
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var aggregated = new Dictionary<Guid, (Medicine Medicine, int SearchCount)>();

        foreach (var search in popularQueries)
        {
            var normalizedQuery = NormalizeMedicineSearchText(search.Query);

            if (normalizedQuery.Length == 0)
            {
                continue;
            }

            var medicine = medicines.FirstOrDefault(x =>
                GetMedicineSearchValues(x).Any(value => value == normalizedQuery));

            medicine ??= medicines.FirstOrDefault(x =>
                GetMedicineSearchValues(x).Any(value =>
                    value.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase) ||
                    normalizedQuery.Contains(value, StringComparison.OrdinalIgnoreCase)));

            if (medicine is null)
            {
                continue;
            }

            if (aggregated.TryGetValue(medicine.Id, out var current))
            {
                aggregated[medicine.Id] = (
                    medicine,
                    current.SearchCount + search.SearchCount);
            }
            else
            {
                aggregated[medicine.Id] = (
                    medicine,
                    search.SearchCount);
            }
        }

        var selected = aggregated.Values
            .OrderByDescending(x => x.SearchCount)
            .ThenBy(x => x.Medicine.Name)
            .Take(normalizedTake)
            .ToList();

        if (selected.Count == 0)
        {
            return [];
        }

        var medicineIds = selected
            .Select(x => x.Medicine.Id)
            .ToList();

        // نستخدم نفس قواعد التوفر الموجودة أصلاً في المشروع.
        var inventoryItems = await context.InventoryItems
            .AsNoTracking()
            .Include(x => x.PharmacyProfile)
                .ThenInclude(x => x.AppUser)
            .Where(x => medicineIds.Contains(x.MedicineId))
            .ToListAsync(cancellationToken);

        var nowUtc = DateTime.UtcNow;

        return selected
            .Select(item =>
            {
                var availableItems = inventoryItems
                    .Where(x =>
                        x.MedicineId == item.Medicine.Id &&
                        x.PharmacyProfile.IsApproved &&
                        x.PharmacyProfile.AppUser.IsActive &&
                        InventoryAvailabilityRules.IsSellable(x, nowUtc))
                    .ToList();

                var visiblePrices = availableItems
                    .Where(x => x.IsPriceVisibleToUsers)
                    .Select(x => (decimal?)x.UnitPrice)
                    .ToList();

                var medicine = item.Medicine;

                return new PopularMedicineDto
                {
                    MedicineId = medicine.Id,
                    MedicineName = medicine.Name,
                    ArabicMedicineName = medicine.ArabicName,
                    MedicineDisplayName =
                        !string.IsNullOrWhiteSpace(medicine.ArabicName)
                            ? medicine.ArabicName
                            : medicine.Name,
                    ScientificName = medicine.ScientificName,
                    ArabicScientificName = medicine.ArabicScientificName,
                    Manufacturer = medicine.Manufacturer,
                    DosageForm = medicine.DosageForm,
                    Capacity = medicine.Capacity,
                    ImageUrl = medicine.ImageUrl,
                    RequiresPrescription = medicine.RequiresPrescription,
                    SearchCount = item.SearchCount,
                    LowestPrice = visiblePrices.Count > 0
                        ? visiblePrices.Min()
                        : null,
                    AvailablePharmaciesCount = availableItems
                        .Select(x => x.PharmacyProfileId)
                        .Distinct()
                        .Count()
                };
            })
            .ToList();
    }

    public async Task<IReadOnlyList<UserPharmacySummaryDto>> GetNearestPharmaciesAsync(
        Guid userId,
        UserNearbyPharmaciesRequest request,
        CancellationToken cancellationToken = default)
    {
        return await searchService.GetNearestPharmaciesAsync(userId, request, cancellationToken);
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
                .Where(x => InventoryAvailabilityRules.IsSellable(x, DateTime.UtcNow))
                .OrderBy(x => x.Medicine.Name)
                .Select(MapInventoryItem)
                .ToList(),
            AvailableMedicinesCount = pharmacy.InventoryItems.Count(x =>
                InventoryAvailabilityRules.IsSellable(x, DateTime.UtcNow)),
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

        var inventoryItem = await context.InventoryItems
            .Include(x => x.Medicine)
            .FirstOrDefaultAsync(
                x => x.PharmacyProfileId == pharmacyId &&
                     x.MedicineId == request.MedicineId,
                cancellationToken)
            ?? throw new InvalidOperationException("This medicine is not available in the selected pharmacy inventory.");

        if (!InventoryAvailabilityRules.IsSellable(inventoryItem, DateTime.UtcNow) ||
            inventoryItem.Quantity < request.RequestedQuantity)
        {
            throw new InvalidOperationException(
                InventoryAvailabilityRules.IsExpired(inventoryItem.ExpiryDateUtc, DateTime.UtcNow)
                    ? "The requested medicine has expired and cannot be ordered."
                    : "The requested quantity is no longer available in this pharmacy.");
        }

        var medicine = inventoryItem.Medicine;

        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");

        var medicineRequest = new MedicineRequest
        {
            PharmacyProfileId = pharmacyId,
            UserId = userId,
            MedicineId = request.MedicineId,
            RequestCode = MedicineRequestWorkflowService.GenerateRequestCode(),
            RequestedQuantity = request.RequestedQuantity,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            ShareMedicalProfileWithPharmacy = request.ShareMedicalProfileWithPharmacy,
            MedicalProfileSharedAtUtc = request.ShareMedicalProfileWithPharmacy ? DateTime.UtcNow : null,
            Status = MedicineRequestStatuses.Pending,
            StatusUpdatedAtUtc = DateTime.UtcNow
        };

        // A medicine displayed on a pharmacy page is reservable. Deducting it here
        // prevents two users from receiving the same last unit while the pharmacy prepares it.
        inventoryItem.Quantity -= request.RequestedQuantity;
        inventoryItem.IsAvailable = inventoryItem.Quantity > 0;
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
            "طلب دواء جديد",
            $"طلب {user.FullName} دواء {medicine.ArabicName ?? medicine.Name} من {pharmacy.PharmacyName}.",
            medicineRequest.Id,
            nameof(MedicineRequest),
            cancellationToken);

        return new UserMedicineRequestResultDto
        {
            RequestId = medicineRequest.Id,
            RequestCode = medicineRequest.RequestCode,
            PharmacyId = pharmacyId,
            MedicineId = medicine.Id,
            PharmacyName = pharmacy.PharmacyName,
            MedicineName = medicine.Name,
            ArabicMedicineName = medicine.ArabicName,
            MedicineDisplayName = medicine.ArabicName ?? medicine.Name,
            RequestedQuantity = request.RequestedQuantity,
            Status = medicineRequest.Status,
            StatusDisplayText = MedicineRequestWorkflow.GetDisplayText(medicineRequest.Status),
            Note = medicineRequest.Note,
            CanCancel = MedicineRequestWorkflow.CanUserCancel(medicineRequest.Status),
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
            .Include(x => x.SuggestedAlternativeMedicine)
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
            .Include(x => x.SuggestedAlternativeMedicine)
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
            .Include(x => x.SuggestedAlternativeMedicine)
            .FirstOrDefaultAsync(x => x.Id == requestId && x.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine request was not found.");

        MedicineRequestWorkflowService.ApplyUserCancellation(medicineRequest, DateTime.UtcNow);

        var reservedInventoryItem = await context.InventoryItems
            .FirstOrDefaultAsync(x =>
                x.PharmacyProfileId == medicineRequest.PharmacyProfileId &&
                x.MedicineId == medicineRequest.MedicineId,
                cancellationToken);

        if (reservedInventoryItem is not null)
        {
            reservedInventoryItem.Quantity += medicineRequest.RequestedQuantity;
            reservedInventoryItem.IsAvailable = true;
        }

        await context.SaveChangesAsync(cancellationToken);

        await notificationService.CreateAsync(
            medicineRequest.PharmacyProfile.AppUserId,
            NotificationTypes.MedicineRequestCancelled,
            "تم إلغاء طلب دواء",
            $"ألغى {medicineRequest.User.FullName} طلب دواء {medicineRequest.Medicine.Name}.",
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

    public async Task DeleteSearchHistoryItemAsync(Guid userId, Guid historyId, CancellationToken cancellationToken = default)
    {
        var historyItem = await context.SearchHistories
            .FirstOrDefaultAsync(x => x.Id == historyId && x.UserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Search history item was not found.");

        context.SearchHistories.Remove(historyItem);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task ClearSearchHistoryAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await context.SearchHistories
            .Where(x => x.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static IEnumerable<string> GetMedicineSearchValues(Medicine medicine)
    {
        var values = new[]
        {
            medicine.Name,
            medicine.ArabicName,
            medicine.ScientificName,
            medicine.ArabicScientificName
        };

        foreach (var value in values)
        {
            var normalized = NormalizeMedicineSearchText(value);

            if (normalized.Length > 0)
            {
                yield return normalized;
            }
        }
    }

    private static string NormalizeMedicineSearchText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return string.Join(
                ' ',
                value.Trim()
                    .ToLowerInvariant()
                    .Split(
                        ' ',
                        StringSplitOptions.RemoveEmptyEntries |
                        StringSplitOptions.TrimEntries))
            .Trim();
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
    private static UserPharmacyMedicineDto MapInventoryItem(InventoryItem inventoryItem) =>
        new()
        {
            MedicineId = inventoryItem.MedicineId,
            MedicineName = inventoryItem.Medicine.Name,
            ArabicMedicineName = inventoryItem.Medicine.ArabicName,
            MedicineDisplayName = inventoryItem.Medicine.ArabicName ?? inventoryItem.Medicine.Name,
            ImageUrl = inventoryItem.Medicine.ImageUrl,
            ScientificName = inventoryItem.Medicine.ScientificName,
            ArabicScientificName = inventoryItem.Medicine.ArabicScientificName,
            Manufacturer = inventoryItem.Medicine.Manufacturer,
            DosageForm = inventoryItem.Medicine.DosageForm,
            Capacity = inventoryItem.Medicine.Capacity,
            SellingPrice = inventoryItem.IsPriceVisibleToUsers ? inventoryItem.UnitPrice : null,
            RequiresPrescription = inventoryItem.Medicine.RequiresPrescription
        };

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
        => MedicineRequestWorkflowService.MapUserSummary(request);

    private static UserMedicineRequestDetailsDto MapUserMedicineRequestDetails(MedicineRequest request, InventoryItem? inventoryItem)
        => MedicineRequestWorkflowService.MapUserDetails(
            request,
            inventoryItem,
            BuildGoogleMapsUrl(request.PharmacyProfile.ExternalPlaceId, request.PharmacyProfile.Latitude, request.PharmacyProfile.Longitude));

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

    private static string BuildDirectionsUrl(
        double originLatitude,
        double originLongitude,
        double destinationLatitude,
        double destinationLongitude) =>
        $"https://www.google.com/maps/dir/?api=1&origin={originLatitude.ToString(CultureInfo.InvariantCulture)},{originLongitude.ToString(CultureInfo.InvariantCulture)}&destination={destinationLatitude.ToString(CultureInfo.InvariantCulture)},{destinationLongitude.ToString(CultureInfo.InvariantCulture)}&travelmode=driving";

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
















