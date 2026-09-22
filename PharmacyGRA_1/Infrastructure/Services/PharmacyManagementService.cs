using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Locations;
using PharmacyProjectGRA.Application.Abstractions.Notifications;
using PharmacyProjectGRA.Application.Abstractions.Pharmacies;
using PharmacyProjectGRA.Application.Common;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Domain.Services;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class PharmacyManagementService(
    PharmacyDbContext context,
    IGooglePlacesService googlePlacesService,
    INotificationService notificationService,
    IPharmacyLocationCacheService pharmacyLocationCacheService) : IPharmacyManagementService
{
    public async Task<PharmacyDashboardDto> GetMyPharmacyAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        return MapDashboard(pharmacy);
    }

    public async Task<PharmacyDashboardDto> UpdateMyProfileAsync(Guid userId, UpdatePharmacyProfileRequest request, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        pharmacy.PharmacyName = request.PharmacyName.Trim();
        pharmacy.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        pharmacy.City = request.City.Trim();
        pharmacy.Area = request.Area.Trim();
        pharmacy.Address = request.Address.Trim();
        pharmacy.HasDeliveryService = request.HasDeliveryService;

        if (!string.IsNullOrWhiteSpace(request.TimeZoneId))
        {
            pharmacy.TimeZoneId = request.TimeZoneId.Trim();
        }

        await context.SaveChangesAsync(cancellationToken);
        return MapDashboard(pharmacy);
    }

    public async Task<PharmacyDashboardDto> UpdateMyLocationAsync(Guid userId, UpdatePharmacyLocationRequest request, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        pharmacy.Latitude = request.Latitude;
        pharmacy.Longitude = request.Longitude;
        pharmacy.LocationSyncedAtUtc = DateTime.UtcNow;
        pharmacy.LocationSource = PharmacyLocationSources.Manual;
        pharmacy.LocationAccuracyMeters = request.AccuracyMeters;
        pharmacy.IsLocationVerified = false;
        pharmacy.LocationVerifiedAtUtc = null;

        if (!string.IsNullOrWhiteSpace(request.City))
        {
            pharmacy.City = request.City.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Area))
        {
            pharmacy.Area = request.Area.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Address))
        {
            pharmacy.Address = request.Address.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.TimeZoneId))
        {
            pharmacy.TimeZoneId = request.TimeZoneId.Trim();
        }

        if (request.TryVerifyWithGoogle)
        {
            try
            {
                var verificationRadius = ResolveVerificationRadius(request.AccuracyMeters);
                var candidates = await googlePlacesService.SearchWithDetailsAsync(
                    new Application.DTOs.Locations.PharmacyLocationSearchRequest
                    {
                        Latitude = request.Latitude,
                        Longitude = request.Longitude,
                        Radius = verificationRadius,
                        MaxResults = 5
                    },
                    cancellationToken);

                var bestMatch = candidates
                    .Where(x => x.Distance <= verificationRadius)
                    .OrderBy(x => x.Distance)
                    .ThenByDescending(x => x.Rating)
                    .FirstOrDefault();

                if (bestMatch is not null)
                {
                    await pharmacyLocationCacheService.SaveAsync([bestMatch], cancellationToken);

                    pharmacy.ExternalPlaceId = bestMatch.PlaceId;
                    pharmacy.LocationSource = PharmacyLocationSources.GooglePlace;
                    pharmacy.IsLocationVerified = true;
                    pharmacy.LocationVerifiedAtUtc = DateTime.UtcNow;

                    if (request.OverwriteNameFromGoogle && !string.IsNullOrWhiteSpace(bestMatch.Name))
                    {
                        pharmacy.PharmacyName = bestMatch.Name;
                    }

                    if (request.OverwriteAddressFromGoogle && !string.IsNullOrWhiteSpace(bestMatch.Address))
                    {
                        pharmacy.Address = bestMatch.Address;
                    }
                }
                else
                {
                    pharmacy.ExternalPlaceId = null;
                }
            }
            catch
            {
                pharmacy.ExternalPlaceId = null;
            }
        }
        else
        {
            pharmacy.ExternalPlaceId = null;
        }

        await context.SaveChangesAsync(cancellationToken);
        return MapDashboard(pharmacy);
    }

    public async Task<PharmacyDashboardDto> LinkMyLocationAsync(Guid userId, LinkPharmacyLocationRequest request, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        var place = await pharmacyLocationCacheService.GetByPlaceIdAsync(request.PlaceId, cancellationToken)
            ?? await googlePlacesService.GetPlaceDetailsAsync(request.PlaceId, cancellationToken)
            ?? throw new KeyNotFoundException("External pharmacy location was not found.");

        await pharmacyLocationCacheService.SaveAsync([place], cancellationToken);

        pharmacy.ExternalPlaceId = place.PlaceId;
        pharmacy.Latitude = place.Latitude;
        pharmacy.Longitude = place.Longitude;
        pharmacy.LocationSyncedAtUtc = DateTime.UtcNow;
        pharmacy.LocationSource = PharmacyLocationSources.GooglePlace;
        pharmacy.IsLocationVerified = true;
        pharmacy.LocationVerifiedAtUtc = DateTime.UtcNow;
        pharmacy.LocationAccuracyMeters = 25;

        if (request.OverwriteName && !string.IsNullOrWhiteSpace(place.Name))
        {
            pharmacy.PharmacyName = place.Name;
        }

        if (request.OverwriteAddress && !string.IsNullOrWhiteSpace(place.Address))
        {
            pharmacy.Address = place.Address;
        }

        await context.SaveChangesAsync(cancellationToken);
        return MapDashboard(pharmacy);
    }

    public async Task<IReadOnlyList<PharmacyLocationCandidateDto>> GetLocationCandidatesAsync(
        Guid userId,
        PharmacyLocationCandidatesRequest request,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        var latitude = request.Latitude ?? pharmacy.Latitude
            ?? throw new InvalidOperationException("Pharmacy location is required. Send latitude and longitude or save the pharmacy location first.");
        var longitude = request.Longitude ?? pharmacy.Longitude
            ?? throw new InvalidOperationException("Pharmacy location is required. Send latitude and longitude or save the pharmacy location first.");

        var places = await googlePlacesService.SearchWithDetailsAsync(
            new Application.DTOs.Locations.PharmacyLocationSearchRequest
            {
                Latitude = latitude,
                Longitude = longitude,
                Radius = request.RadiusInMeters,
                MaxResults = Math.Max(request.Take, 5)
            },
            cancellationToken);

        if (places.Count > 0)
        {
            await pharmacyLocationCacheService.SaveAsync(places, cancellationToken);
        }

        var mapped = places
            .OrderBy(x => x.Distance)
            .ThenByDescending(x => x.Rating)
            .Take(request.Take)
            .Select((x, index) => new PharmacyLocationCandidateDto
            {
                PlaceId = x.PlaceId,
                Name = x.Name,
                Address = x.Address,
                Latitude = x.Latitude,
                Longitude = x.Longitude,
                DistanceMeters = x.Distance,
                Rating = x.Rating,
                TotalRatings = x.TotalRatings,
                IsOpenNow = x.IsOpenNow,
                PhotoUrl = x.PhotoUrl,
                GoogleMapsUrl = x.GoogleMapsUrl,
                IsBestMatch = index == 0
            })
            .ToList();

        return mapped;
    }

    public async Task<IReadOnlyList<PharmacyWorkingPeriodDto>> GetMyWorkingHoursAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        return pharmacy.WorkingHours
            .OrderBy(x => x.DayOfWeek)
            .ThenBy(x => x.OpenTime)
            .Select(MapWorkingHour)
            .ToList();
    }

    public async Task<IReadOnlyList<PharmacyWorkingPeriodDto>> ReplaceMyWorkingHoursAsync(Guid userId, UpdatePharmacyWorkingHoursRequest request, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);

        context.WorkingHours.RemoveRange(pharmacy.WorkingHours.ToList());

        var newPeriods = request.Periods
            .Select(x => new WorkingHour
            {
                PharmacyProfileId = pharmacy.Id,
                DayOfWeek = x.DayOfWeek,
                OpenTime = x.IsClosed ? null : x.OpenTime,
                CloseTime = x.IsClosed ? null : x.CloseTime,
                IsClosed = x.IsClosed
            })
            .ToList();

        await context.WorkingHours.AddRangeAsync(newPeriods, cancellationToken);
        pharmacy.WorkingHours = newPeriods;

        await context.SaveChangesAsync(cancellationToken);

        return newPeriods
            .OrderBy(x => x.DayOfWeek)
            .ThenBy(x => x.OpenTime)
            .Select(MapWorkingHour)
            .ToList();
    }

    public async Task<PharmacyOpenStatusDto> GetMyOpenStatusAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        var status = PharmacyScheduleHelper.EvaluateOpenStatus(pharmacy, DateTimeOffset.UtcNow);

        return new PharmacyOpenStatusDto
        {
            PharmacyId = pharmacy.Id,
            IsOpenNow = status.IsOpenNow,
            StatusText = status.StatusText,
            LocalDateTime = status.LocalDateTime,
            TimeZoneId = status.TimeZoneId
        };
    }

    public async Task<IReadOnlyList<PharmacyInventoryItemDto>> GetMyAvailableMedicinesAsync(
        Guid userId,
        PharmacyInventoryQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        var query = context.InventoryItems
            .AsNoTracking()
            .Include(x => x.Medicine)
            .Where(x => x.PharmacyProfileId == pharmacy.Id);
        var todayUtc = DateTime.UtcNow.Date;

        if (request.AvailableOnly)
        {
            query = query.Where(x =>
                x.IsAvailable &&
                x.Quantity > 0 &&
                (!x.ExpiryDateUtc.HasValue || x.ExpiryDateUtc.Value >= todayUtc));
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var normalized = request.SearchTerm.Trim();
            var normalizedName = MedicineNameNormalizer.Normalize(normalized);
            query = query.Where(x =>
                (x.Medicine.Barcode != null && x.Medicine.Barcode == normalized) ||
                x.Medicine.Name.Contains(normalized) ||
                (x.Medicine.ArabicName != null && x.Medicine.ArabicName.Contains(normalized)) ||
                (normalizedName.Length > 0 && x.Medicine.ArabicNameNormalized != null && x.Medicine.ArabicNameNormalized.Contains(normalizedName)) ||
                (x.Medicine.ScientificName != null && x.Medicine.ScientificName.Contains(normalized)) ||
                (x.Medicine.ArabicScientificName != null && x.Medicine.ArabicScientificName.Contains(normalized)) ||
                (normalizedName.Length > 0 && x.Medicine.Aliases.Any(alias => alias.NormalizedValue.Contains(normalizedName))) ||
                (x.Medicine.Manufacturer != null && x.Medicine.Manufacturer.Contains(normalized)));
        }

        var items = await query
            .OrderBy(x => x.Medicine.Name)
            .ToListAsync(cancellationToken);

        return items
            .Where(x => MatchesStockStatus(x, request.StockStatus))
            .Where(x => !request.ExpiringWithinDays.HasValue || IsExpiringWithinDays(x.ExpiryDateUtc, request.ExpiringWithinDays.Value))
            .Select(MapInventoryItem)
            .ToList();
    }

    public async Task<PharmacyInventoryItemDto> AddMedicineAsync(Guid userId, UpsertPharmacyInventoryRequest request, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);

        var medicine = await context.Medicines
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.MedicineId, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine was not found in the master catalog.");

        var inventoryItem = await context.InventoryItems
            .Include(x => x.Medicine)
            .FirstOrDefaultAsync(
                x => x.PharmacyProfileId == pharmacy.Id && x.MedicineId == request.MedicineId,
                cancellationToken);

        var previousQuantity = inventoryItem?.Quantity ?? 0;
        var isNewItem = inventoryItem is null;

        if (inventoryItem is null)
        {
            inventoryItem = new InventoryItem
            {
                PharmacyProfileId = pharmacy.Id,
                MedicineId = request.MedicineId
            };

            await context.InventoryItems.AddAsync(inventoryItem, cancellationToken);
        }

        inventoryItem.Quantity = request.Quantity;
        inventoryItem.UnitPrice = request.UnitPrice;
        inventoryItem.IsPriceVisibleToUsers = request.IsPriceVisibleToUsers;
        inventoryItem.IsAvailable = request.IsAvailable && request.Quantity > 0;
        inventoryItem.ExpiryDateUtc = request.ExpiryDateUtc;
        inventoryItem.LowStockThreshold = request.LowStockThreshold;

        if (isNewItem || request.Quantity > previousQuantity)
        {
            inventoryItem.LastRestockedAtUtc = DateTime.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
        inventoryItem.Medicine = medicine;

        return MapInventoryItem(inventoryItem);
    }

    public async Task<PharmacyInventoryItemDto> AddManualMedicineAsync(
        Guid userId,
        CreateManualPharmacyMedicineRequest request,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        var name = request.Name.Trim();
        var scientificName = Clean(request.ScientificName);
        var manufacturer = Clean(request.Manufacturer);
        var barcode = Clean(request.Barcode);

        if (barcode is not null && await context.Medicines.AsNoTracking().AnyAsync(x => x.Barcode == barcode, cancellationToken))
        {
            throw new InvalidOperationException("الباركود مستخدم لدواء موجود مسبقًا في الدليل.");
        }

        var duplicateExists = await context.Medicines.AsNoTracking().AnyAsync(
            medicine => medicine.Name == name &&
                medicine.ScientificName == scientificName &&
                medicine.Manufacturer == manufacturer,
            cancellationToken);

        if (duplicateExists)
        {
            throw new InvalidOperationException("الدواء موجود مسبقًا في الدليل؛ اختره من دليل الأدوية بدل إنشاء سجل مكرر.");
        }

        var medicine = new Medicine
        {
            Name = name,
            Barcode = barcode,
            ArabicName = Clean(request.ArabicName),
            ArabicNameNormalized = NormalizeOrNull(request.ArabicName),
            ScientificName = scientificName,
            ArabicScientificName = Clean(request.ArabicScientificName),
            ArabicScientificNameNormalized = NormalizeOrNull(request.ArabicScientificName),
            Manufacturer = manufacturer,
            DosageForm = Clean(request.DosageForm),
            PackageSize = Clean(request.PackageSize),
            Capacity = Clean(request.Capacity),
            Composition = Clean(request.Composition),
            Description = Clean(request.Description),
            RequiresPrescription = request.RequiresPrescription,
            PurchasePrice = 0,
            SellingPrice = request.UnitPrice,
            QuantityInStock = 0
        };

        var inventoryItem = new InventoryItem
        {
            PharmacyProfileId = pharmacy.Id,
            Medicine = medicine,
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            IsPriceVisibleToUsers = request.IsPriceVisibleToUsers,
            IsAvailable = request.IsAvailable && request.Quantity > 0,
            ExpiryDateUtc = request.ExpiryDateUtc,
            LowStockThreshold = request.LowStockThreshold,
            LastRestockedAtUtc = request.Quantity > 0 ? DateTime.UtcNow : null
        };

        await context.InventoryItems.AddAsync(inventoryItem, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return MapInventoryItem(inventoryItem);
    }

    public async Task<IReadOnlyList<PharmacyInventoryItemDto>> AddMedicinesBatchAsync(
        Guid userId,
        AddPharmacyInventoryBatchRequest request,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        var medicineIds = request.Items.Select(item => item.MedicineId).ToList();
        var medicines = await context.Medicines
            .Where(medicine => medicineIds.Contains(medicine.Id))
            .ToDictionaryAsync(medicine => medicine.Id, cancellationToken);

        if (medicines.Count != medicineIds.Count)
        {
            throw new KeyNotFoundException("تعذر العثور على دواء واحد أو أكثر ضمن دليل الأدوية.");
        }

        var existingItems = await context.InventoryItems
            .Include(item => item.Medicine)
            .Where(item => item.PharmacyProfileId == pharmacy.Id && medicineIds.Contains(item.MedicineId))
            .ToDictionaryAsync(item => item.MedicineId, cancellationToken);

        var result = new List<InventoryItem>(request.Items.Count);
        foreach (var itemRequest in request.Items)
        {
            var isNew = !existingItems.TryGetValue(itemRequest.MedicineId, out var inventoryItem);
            if (isNew)
            {
                inventoryItem = new InventoryItem
                {
                    PharmacyProfileId = pharmacy.Id,
                    MedicineId = itemRequest.MedicineId,
                    Medicine = medicines[itemRequest.MedicineId]
                };
                await context.InventoryItems.AddAsync(inventoryItem, cancellationToken);
            }

            var previousQuantity = inventoryItem!.Quantity;
            inventoryItem.Quantity = itemRequest.Quantity;
            inventoryItem.UnitPrice = itemRequest.UnitPrice;
            inventoryItem.IsPriceVisibleToUsers = itemRequest.IsPriceVisibleToUsers;
            inventoryItem.IsAvailable = itemRequest.IsAvailable && itemRequest.Quantity > 0;
            inventoryItem.ExpiryDateUtc = itemRequest.ExpiryDateUtc;
            inventoryItem.LowStockThreshold = itemRequest.LowStockThreshold;
            if (isNew || itemRequest.Quantity > previousQuantity)
            {
                inventoryItem.LastRestockedAtUtc = DateTime.UtcNow;
            }

            result.Add(inventoryItem);
        }

        await context.SaveChangesAsync(cancellationToken);
        return result.Select(MapInventoryItem).ToList();
    }

    public async Task<PharmacyInventoryItemDto> UpdateMedicineAsync(
        Guid userId,
        Guid inventoryItemId,
        UpdatePharmacyInventoryItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        var inventoryItem = await context.InventoryItems
            .Include(x => x.Medicine)
            .FirstOrDefaultAsync(x => x.Id == inventoryItemId && x.PharmacyProfileId == pharmacy.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Inventory item was not found.");

        var previousQuantity = inventoryItem.Quantity;

        inventoryItem.Quantity = request.Quantity;
        inventoryItem.UnitPrice = request.UnitPrice;
        inventoryItem.IsPriceVisibleToUsers = request.IsPriceVisibleToUsers;
        inventoryItem.IsAvailable = request.IsAvailable && request.Quantity > 0;
        inventoryItem.ExpiryDateUtc = request.ExpiryDateUtc;
        inventoryItem.LowStockThreshold = request.LowStockThreshold;

        if (request.Quantity > previousQuantity)
        {
            inventoryItem.LastRestockedAtUtc = DateTime.UtcNow;
        }

        await context.SaveChangesAsync(cancellationToken);
        return MapInventoryItem(inventoryItem);
    }

    public async Task RemoveMedicineAsync(Guid userId, Guid inventoryItemId, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetTrackedPharmacyAsync(userId, cancellationToken);
        var inventoryItem = await context.InventoryItems
            .FirstOrDefaultAsync(x => x.Id == inventoryItemId && x.PharmacyProfileId == pharmacy.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Inventory item was not found.");

        context.InventoryItems.Remove(inventoryItem);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PharmacyRequestSummaryDto>> GetMyRequestsAsync(Guid userId, PharmacyRequestQueryRequest request, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetPharmacyReferenceAsync(userId, cancellationToken);
        var query = context.MedicineRequests
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Medicine)
            .Include(x => x.SuggestedAlternativeMedicine)
            .Where(x => x.PharmacyProfileId == pharmacy.Id);

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var normalizedStatus = MedicineRequestWorkflow.Normalize(request.Status);
            query = query.Where(x => x.Status == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var normalized = request.SearchTerm.Trim();
            var normalizedName = MedicineNameNormalizer.Normalize(normalized);
            query = query.Where(x =>
                x.Medicine.Name.Contains(normalized) ||
                (x.Medicine.ArabicName != null && x.Medicine.ArabicName.Contains(normalized)) ||
                (normalizedName.Length > 0 && x.Medicine.ArabicNameNormalized != null && x.Medicine.ArabicNameNormalized.Contains(normalizedName)) ||
                (normalizedName.Length > 0 && x.Medicine.Aliases.Any(alias => alias.NormalizedValue.Contains(normalizedName))) ||
                x.User.FullName.Contains(normalized) ||
                (x.User.PhoneNumber != null && x.User.PhoneNumber.Contains(normalized)));
        }

        var items = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(request.Take)
            .ToListAsync(cancellationToken);

        return items.Select(MapRequestSummary).ToList();
    }

    public async Task<PharmacyRequestDetailsDto> GetMyRequestByIdAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetPharmacyReferenceAsync(userId, cancellationToken);
        var request = await context.MedicineRequests
            .AsNoTracking()
            .Include(x => x.User)
                .ThenInclude(x => x.MedicalProfile)
            .Include(x => x.Medicine)
            .Include(x => x.SuggestedAlternativeMedicine)
            .Include(x => x.PharmacyProfile)
            .FirstOrDefaultAsync(x => x.Id == requestId && x.PharmacyProfileId == pharmacy.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine request was not found.");

        var inventoryItem = await context.InventoryItems
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PharmacyProfileId == pharmacy.Id && x.MedicineId == request.MedicineId, cancellationToken);

        var alternativeCandidates = await GetAlternativeCandidatesAsync(pharmacy.Id, request.Medicine, cancellationToken);

        return MapRequestDetails(request, inventoryItem, alternativeCandidates);
    }

    public async Task<PharmacyRequestDetailsDto> RespondToRequestAsync(Guid userId, Guid requestId, RespondToMedicineRequestRequest request, CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetPharmacyReferenceAsync(userId, cancellationToken);
        var medicineRequest = await context.MedicineRequests
            .Include(x => x.User)
                .ThenInclude(x => x.MedicalProfile)
            .Include(x => x.Medicine)
            .Include(x => x.SuggestedAlternativeMedicine)
            .Include(x => x.PharmacyProfile)
            .FirstOrDefaultAsync(x => x.Id == requestId && x.PharmacyProfileId == pharmacy.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine request was not found.");

        var inventoryItem = await context.InventoryItems
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PharmacyProfileId == pharmacy.Id && x.MedicineId == medicineRequest.MedicineId, cancellationToken);

        var responseStatus = MedicineRequestWorkflow.NormalizePharmacyResponse(request.Status);

        // The quantity was already verified and reserved atomically when the user
        // created the request. The remaining inventory may legitimately be zero.

        var suggestedAlternativeMedicine = request.SuggestedAlternativeMedicineId.HasValue
            ? await GetValidatedAlternativeMedicineAsync(
                pharmacy.Id,
                medicineRequest.Medicine,
                request.SuggestedAlternativeMedicineId.Value,
                cancellationToken)
            : null;

        MedicineRequestWorkflowService.ApplyPharmacyResponse(
            medicineRequest,
            request.Status,
            request.PharmacyResponseNote,
            suggestedAlternativeMedicine,
            DateTime.UtcNow);

        await context.SaveChangesAsync(cancellationToken);

        await notificationService.CreateAsync(
            medicineRequest.UserId,
            NotificationTypes.MedicineRequestStatusUpdated,
            MedicineRequestWorkflowService.BuildNotificationTitle(medicineRequest.Status),
            MedicineRequestWorkflowService.BuildNotificationMessage(
                pharmacy.PharmacyName,
                medicineRequest.Medicine.ArabicName ?? medicineRequest.Medicine.Name,
                medicineRequest.Status,
                medicineRequest.PharmacyResponseNote,
                suggestedAlternativeMedicine),
            medicineRequest.Id,
            nameof(MedicineRequest),
            cancellationToken);

        medicineRequest.SuggestedAlternativeMedicine = suggestedAlternativeMedicine;
        var alternativeCandidates = await GetAlternativeCandidatesAsync(pharmacy.Id, medicineRequest.Medicine, cancellationToken);

        return MapRequestDetails(medicineRequest, inventoryItem, alternativeCandidates);
    }

    public async Task<PharmacyRequestDetailsDto> ConfirmMedicinePickupAsync(
        Guid userId,
        Guid requestId,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await GetPharmacyReferenceAsync(userId, cancellationToken);
        var medicineRequest = await context.MedicineRequests
            .Include(x => x.User)
                .ThenInclude(x => x.MedicalProfile)
            .Include(x => x.Medicine)
            .Include(x => x.SuggestedAlternativeMedicine)
            .Include(x => x.PharmacyProfile)
            .FirstOrDefaultAsync(x => x.Id == requestId && x.PharmacyProfileId == pharmacy.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine request was not found.");

        if (!MedicineRequestWorkflow.CanTransition(medicineRequest.Status, MedicineRequestStatuses.Completed))
        {
            throw new InvalidOperationException("Only a ready medicine reservation can be confirmed as collected.");
        }

        medicineRequest.Status = MedicineRequestStatuses.Completed;
        medicineRequest.StatusUpdatedAtUtc = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        await notificationService.CreateAsync(
            medicineRequest.UserId,
            NotificationTypes.MedicineRequestStatusUpdated,
            MedicineRequestWorkflowService.BuildNotificationTitle(medicineRequest.Status),
            MedicineRequestWorkflowService.BuildNotificationMessage(
                pharmacy.PharmacyName,
                medicineRequest.Medicine.ArabicName ?? medicineRequest.Medicine.Name,
                medicineRequest.Status,
                null,
                null),
            medicineRequest.Id,
            nameof(MedicineRequest),
            cancellationToken);

        var inventoryItem = await context.InventoryItems
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PharmacyProfileId == pharmacy.Id && x.MedicineId == medicineRequest.MedicineId, cancellationToken);
        var alternatives = await GetAlternativeCandidatesAsync(pharmacy.Id, medicineRequest.Medicine, cancellationToken);
        return MapRequestDetails(medicineRequest, inventoryItem, alternatives);
    }

    public async Task<PagedResult<MedicineDto>> SearchCatalogMedicinesAsync(MedicineQueryRequest request, CancellationToken cancellationToken = default)
    {
        var query = context.Medicines.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var normalized = request.SearchTerm.Trim();
            var normalizedName = MedicineNameNormalizer.Normalize(normalized);
            query = query.Where(x =>
                (x.Barcode != null && x.Barcode == normalized) ||
                x.Name.Contains(normalized) ||
                (x.ArabicName != null && x.ArabicName.Contains(normalized)) ||
                (normalizedName.Length > 0 && x.ArabicNameNormalized != null && x.ArabicNameNormalized.Contains(normalizedName)) ||
                (x.ScientificName != null && x.ScientificName.Contains(normalized)) ||
                (x.ArabicScientificName != null && x.ArabicScientificName.Contains(normalized)) ||
                (normalizedName.Length > 0 && x.Aliases.Any(alias => alias.NormalizedValue.Contains(normalizedName))) ||
                (x.Manufacturer != null && x.Manufacturer.Contains(normalized)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.Name)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new MedicineDto
            {
                Id = x.Id,
                Name = x.Name,
                Barcode = x.Barcode,
                ArabicName = x.ArabicName,
                DisplayName = x.ArabicName ?? x.Name,
                ImageUrl = x.ImageUrl,
                ScientificName = x.ScientificName,
                ArabicScientificName = x.ArabicScientificName,
                PurchasePrice = x.PurchasePrice,
                SellingPrice = x.SellingPrice,
                QuantityInStock = x.QuantityInStock,
                Manufacturer = x.Manufacturer,
                DosageForm = x.DosageForm,
                PackageSize = x.PackageSize,
                Capacity = x.Capacity,
                Composition = x.Composition,
                Description = x.Description,
                RequiresPrescription = x.RequiresPrescription
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<MedicineDto>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize)
        };
    }

    public async Task<IReadOnlyList<UserPharmacySummaryDto>> GetRegisteredNearbyAsync(
        double latitude,
        double longitude,
        int radiusInMeters,
        int take,
        CancellationToken cancellationToken = default)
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
            .Select(x => MapUserPharmacySummary(x, latitude, longitude))
            .OrderBy(x => x.DistanceMeters)
            .ThenByDescending(x => x.IsOpenNow)
            .ThenByDescending(x => x.IsLocationVerified)
            .ThenByDescending(x => x.HasDeliveryService)
            .ToList();

        var withinRadius = mapped
            .Where(x => x.DistanceMeters <= normalizedRadius)
            .Take(normalizedTake)
            .ToList();

        return withinRadius.Count > 0
            ? withinRadius
            : mapped.Take(normalizedTake).ToList();
    }

    public async Task<UserPharmacyDetailsDto?> GetRegisteredDetailsAsync(
        Guid pharmacyId,
        double? latitude,
        double? longitude,
        Guid? currentUserId,
        CancellationToken cancellationToken = default)
    {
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

        var summary = MapUserPharmacySummary(pharmacy, latitude, longitude);
        var currentUserRating = currentUserId.HasValue
            ? pharmacy.Ratings.FirstOrDefault(x => x.UserId == currentUserId.Value)
            : null;

        var availableMedicines = pharmacy.InventoryItems
            .Where(x => InventoryAvailabilityRules.IsSellable(x, DateTime.UtcNow))
            .OrderBy(x => x.Medicine.Name)
            .Select(MapUserVisibleInventoryItem)
            .ToList();


        return new UserPharmacyDetailsDto
        {
            Pharmacy = summary,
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
            AvailableMedicines = availableMedicines,
            AvailableMedicinesCount = availableMedicines.Count,
            TotalInventoryItems = pharmacy.InventoryItems.Count,
            CurrentUserRating = currentUserRating?.Score,
            CurrentUserComment = currentUserRating?.Comment
        };
    }

    private async Task<PharmacyProfile> GetTrackedPharmacyAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await context.PharmacyProfiles
            .Include(x => x.AppUser)
            .Include(x => x.Ratings)
            .Include(x => x.InventoryItems)
                .ThenInclude(x => x.Medicine)
            .Include(x => x.WorkingHours)
            .Include(x => x.MedicineRequests)
            .Include(x => x.LicenseVerifications)
            .FirstOrDefaultAsync(x => x.AppUserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Pharmacy profile was not found for the current user.");
    }

    private async Task<PharmacyProfile> GetPharmacyReferenceAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await context.PharmacyProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AppUserId == userId, cancellationToken)
            ?? throw new KeyNotFoundException("Pharmacy profile was not found for the current user.");
    }

    private static PharmacyDashboardDto MapDashboard(PharmacyProfile pharmacy)
    {
        var licenseVerification = pharmacy.LicenseVerifications
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefault();
        var status = PharmacyScheduleHelper.EvaluateOpenStatus(pharmacy, DateTimeOffset.UtcNow);
        var ratingsCount = pharmacy.Ratings.Count;
        var averageRating = ratingsCount == 0 ? 0 : Math.Round(pharmacy.Ratings.Average(x => x.Score), 2);
        var inventoryItems = pharmacy.InventoryItems.ToList();
        var nowUtc = DateTime.UtcNow;
        var availableCount = inventoryItems.Count(x => InventoryAvailabilityRules.IsSellable(x, nowUtc));
        var inStockCount = inventoryItems.Count(x => GetStockStatus(x) == InventoryStockStatuses.InStock);
        var lowStockCount = inventoryItems.Count(x => GetStockStatus(x) == InventoryStockStatuses.LowStock);
        var outOfStockCount = inventoryItems.Count(x => GetStockStatus(x) == InventoryStockStatuses.OutOfStock);
        var expiredItems = inventoryItems
            .Where(x => GetStockStatus(x) == InventoryStockStatuses.Expired)
            .OrderBy(x => x.ExpiryDateUtc)
            .Take(5)
            .Select(x => MapInventoryAlert(x, InventoryStockStatuses.Expired))
            .ToList();
        var expiringSoonItems = inventoryItems
            .Where(x => IsExpiringSoon(x.ExpiryDateUtc))
            .OrderBy(x => x.ExpiryDateUtc)
            .Take(5)
            .Select(x => MapInventoryAlert(x, "ExpiringSoon"))
            .ToList();
        var lowStockItems = inventoryItems
            .Where(x => GetStockStatus(x) == InventoryStockStatuses.LowStock)
            .OrderBy(x => x.Quantity)
            .Take(5)
            .Select(x => MapInventoryAlert(x, "LowStock"))
            .ToList();
        var pendingRequestsCount = pharmacy.MedicineRequests.Count(x => x.Status == MedicineRequestStatuses.Pending);
        var activeRequestsCount = pharmacy.MedicineRequests.Count(x => MedicineRequestWorkflow.IsActiveStatus(x.Status));

        return new PharmacyDashboardDto
        {
            PharmacyId = pharmacy.Id,
            PharmacyName = pharmacy.PharmacyName,
            LicenseNumber = pharmacy.LicenseNumber,
            City = pharmacy.City,
            Area = pharmacy.Area,
            Address = pharmacy.Address,
            Description = pharmacy.Description,
            PhoneNumber = pharmacy.AppUser.PhoneNumber,
            Latitude = pharmacy.Latitude,
            Longitude = pharmacy.Longitude,
            HasLocation = pharmacy.Latitude.HasValue && pharmacy.Longitude.HasValue,
            ExternalPlaceId = pharmacy.ExternalPlaceId,
            LocationSyncedAtUtc = pharmacy.LocationSyncedAtUtc,
            LocationSource = pharmacy.LocationSource,
            IsLocationVerified = pharmacy.IsLocationVerified,
            LocationAccuracyMeters = pharmacy.LocationAccuracyMeters,
            LocationVerifiedAtUtc = pharmacy.LocationVerifiedAtUtc,
            LocationGoogleMapsUrl = BuildGoogleMapsUrl(pharmacy.ExternalPlaceId),
            TimeZoneId = status.TimeZoneId,
            HasDeliveryService = pharmacy.HasDeliveryService,
            IsApproved = pharmacy.IsApproved,
            LicenseVerificationStatus = licenseVerification?.Status,
            LicenseVerificationMatchScore = licenseVerification?.MatchScore,
            IsLicenseNameMatch = licenseVerification?.IsNameMatch,
            LicenseVerificationSubmittedAtUtc = licenseVerification?.CreatedAtUtc,
            LicenseVerificationProcessedAtUtc = licenseVerification?.ProcessedAtUtc,
            IsOpenNow = status.IsOpenNow,
            StatusText = status.StatusText,
            AverageRating = averageRating,
            RatingsCount = ratingsCount,
            InventoryItemsCount = inventoryItems.Count,
            AvailableMedicinesCount = availableCount,
            InStockCount = inStockCount,
            LowStockCount = lowStockCount,
            OutOfStockCount = outOfStockCount,
            ExpiredCount = inventoryItems.Count(x => GetStockStatus(x) == InventoryStockStatuses.Expired),
            ExpiringSoonCount = expiringSoonItems.Count,
            PendingRequestsCount = pendingRequestsCount,
            ActiveRequestsCount = activeRequestsCount,
            HasWorkingHoursConfigured = pharmacy.WorkingHours.Any(),
            ProfileCompletionPercentage = CalculateProfileCompletionPercentage(pharmacy),
            ExpiringSoonItems = expiringSoonItems,
            ExpiredItems = expiredItems,
            LowStockItems = lowStockItems
        };
    }

    private static PharmacyWorkingPeriodDto MapWorkingHour(WorkingHour workingHour) =>
        new()
        {
            Id = workingHour.Id,
            DayOfWeek = workingHour.DayOfWeek,
            OpenTime = workingHour.OpenTime,
            CloseTime = workingHour.CloseTime,
            IsClosed = workingHour.IsClosed
        };

    private static UserPharmacyMedicineDto MapUserVisibleInventoryItem(InventoryItem inventoryItem) =>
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

    private static PharmacyInventoryItemDto MapInventoryItem(InventoryItem inventoryItem) =>
        new()
        {
            InventoryItemId = inventoryItem.Id,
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
            SellingPrice = inventoryItem.UnitPrice,
            IsPriceVisibleToUsers = inventoryItem.IsPriceVisibleToUsers,
            Quantity = inventoryItem.Quantity,
            IsAvailable = InventoryAvailabilityRules.IsSellable(inventoryItem, DateTime.UtcNow),
            ExpiryDateUtc = inventoryItem.ExpiryDateUtc,
            LowStockThreshold = inventoryItem.LowStockThreshold,
            LastRestockedAtUtc = inventoryItem.LastRestockedAtUtc,
            StockStatus = GetStockStatus(inventoryItem),
            DaysUntilExpiry = GetDaysUntilExpiry(inventoryItem.ExpiryDateUtc),
            RequiresPrescription = inventoryItem.Medicine.RequiresPrescription
        };

    private static UserPharmacySummaryDto MapUserPharmacySummary(PharmacyProfile pharmacy, double? userLatitude, double? userLongitude)
    {
        var ratingsCount = pharmacy.Ratings.Count;
        var averageRating = ratingsCount == 0 ? 0 : Math.Round(pharmacy.Ratings.Average(x => x.Score), 2);
        var distanceMeters = 0d;

        if (userLatitude.HasValue && userLongitude.HasValue && pharmacy.Latitude.HasValue && pharmacy.Longitude.HasValue)
        {
            distanceMeters = DistanceHelper.CalculateDistanceMeters(
                userLatitude.Value,
                userLongitude.Value,
                pharmacy.Latitude.Value,
                pharmacy.Longitude.Value);
        }

        var status = PharmacyScheduleHelper.EvaluateOpenStatus(pharmacy, DateTimeOffset.UtcNow);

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
            HasDeliveryService = pharmacy.HasDeliveryService,
            IsLocationVerified = pharmacy.IsLocationVerified,
            IsApproved = pharmacy.IsApproved,
            IsOpenNow = status.IsOpenNow,
            StatusText = status.StatusText
        };
    }

    private static PharmacyDashboardInventoryAlertDto MapInventoryAlert(InventoryItem inventoryItem, string alertType) =>
        new()
        {
            InventoryItemId = inventoryItem.Id,
            MedicineId = inventoryItem.MedicineId,
            MedicineName = inventoryItem.Medicine.Name,
            Quantity = inventoryItem.Quantity,
            LowStockThreshold = inventoryItem.LowStockThreshold,
            ExpiryDateUtc = inventoryItem.ExpiryDateUtc,
            DaysUntilExpiry = GetDaysUntilExpiry(inventoryItem.ExpiryDateUtc),
            AlertType = alertType
        };

    private static PharmacyRequestSummaryDto MapRequestSummary(MedicineRequest request) =>
        MedicineRequestWorkflowService.MapPharmacySummary(request);

    private static PharmacyRequestDetailsDto MapRequestDetails(
        MedicineRequest request,
        InventoryItem? inventoryItem,
        IReadOnlyList<MedicineAlternativeSuggestionDto> alternativeCandidates) =>
        MedicineRequestWorkflowService.MapPharmacyDetails(request, inventoryItem, alternativeCandidates);

    private async Task<IReadOnlyList<MedicineAlternativeSuggestionDto>> GetAlternativeCandidatesAsync(
        Guid pharmacyId,
        Medicine requestedMedicine,
        CancellationToken cancellationToken)
    {
        var candidates = await context.InventoryItems
            .AsNoTracking()
            .Include(x => x.Medicine)
            .Where(x =>
                x.PharmacyProfileId == pharmacyId &&
                x.IsAvailable &&
                x.Quantity > 0 &&
                (!x.ExpiryDateUtc.HasValue || x.ExpiryDateUtc.Value >= DateTime.UtcNow.Date) &&
                x.MedicineId != requestedMedicine.Id)
            .OrderBy(x => x.Medicine.Name)
            .ToListAsync(cancellationToken);

        return candidates
            .Where(x => IsValidAlternativeMedicine(requestedMedicine, x.Medicine))
            .Take(10)
            .Select(x => MedicineRequestWorkflowService.MapAlternativeSuggestion(x.Medicine)!)
            .ToList();
    }

    private async Task<Medicine> GetValidatedAlternativeMedicineAsync(
        Guid pharmacyId,
        Medicine requestedMedicine,
        Guid suggestedAlternativeMedicineId,
        CancellationToken cancellationToken)
    {
        var alternativeItem = await context.InventoryItems
            .AsNoTracking()
            .Include(x => x.Medicine)
            .FirstOrDefaultAsync(
                x => x.PharmacyProfileId == pharmacyId && x.MedicineId == suggestedAlternativeMedicineId,
                cancellationToken)
            ?? throw new KeyNotFoundException("Suggested alternative medicine was not found in this pharmacy.");

        if (!InventoryAvailabilityRules.IsSellable(alternativeItem, DateTime.UtcNow))
        {
            throw new InvalidOperationException("Suggested alternative medicine is not currently available in this pharmacy.");
        }

        if (!IsValidAlternativeMedicine(requestedMedicine, alternativeItem.Medicine))
        {
            throw new InvalidOperationException("Suggested alternative medicine must match the requested medicine by scientific name or composition and remain compatible in dosage form and capacity.");
        }

        return alternativeItem.Medicine;
    }

    private static bool IsValidAlternativeMedicine(Medicine requestedMedicine, Medicine candidateMedicine)
    {
        if (candidateMedicine.Id == requestedMedicine.Id)
        {
            return false;
        }

        var sameScientificName = MatchesRequiredText(requestedMedicine.ScientificName, candidateMedicine.ScientificName);
        var sameComposition = MatchesRequiredText(requestedMedicine.Composition, candidateMedicine.Composition);

        if (!sameScientificName && !sameComposition)
        {
            return false;
        }

        return MatchesOptionalText(requestedMedicine.DosageForm, candidateMedicine.DosageForm) &&
               MatchesOptionalText(requestedMedicine.Capacity, candidateMedicine.Capacity);
    }

    private static bool MatchesRequiredText(string? left, string? right)
    {
        var normalizedLeft = NormalizeMedicineText(left);
        var normalizedRight = NormalizeMedicineText(right);
        return !string.IsNullOrWhiteSpace(normalizedLeft) &&
               string.Equals(normalizedLeft, normalizedRight, StringComparison.Ordinal);
    }

    private static bool MatchesOptionalText(string? left, string? right)
    {
        var normalizedLeft = NormalizeMedicineText(left);
        var normalizedRight = NormalizeMedicineText(right);

        if (string.IsNullOrWhiteSpace(normalizedLeft) || string.IsNullOrWhiteSpace(normalizedRight))
        {
            return true;
        }

        return string.Equals(normalizedLeft, normalizedRight, StringComparison.Ordinal);
    }

    private static string NormalizeMedicineText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return new string(value
            .Trim()
            .ToUpperInvariant()
            .Where(char.IsLetterOrDigit)
            .ToArray());
    }

    private static string? Clean(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }

    private static string? NormalizeOrNull(string? value)
    {
        var normalized = MedicineNameNormalizer.Normalize(value);
        return normalized.Length == 0 ? null : normalized;
    }

    private static string GetStockStatus(InventoryItem inventoryItem) =>
        InventoryAvailabilityRules.GetStockStatus(inventoryItem, DateTime.UtcNow);

    private static bool MatchesStockStatus(InventoryItem inventoryItem, string? stockStatus)
    {
        if (string.IsNullOrWhiteSpace(stockStatus))
        {
            return true;
        }

        return string.Equals(GetStockStatus(inventoryItem), stockStatus, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsExpiringSoon(DateTime? expiryDateUtc)
    {
        var daysUntilExpiry = GetDaysUntilExpiry(expiryDateUtc);
        return daysUntilExpiry.HasValue && daysUntilExpiry.Value >= 0 && daysUntilExpiry.Value <= 30;
    }

    private static bool IsExpiringWithinDays(DateTime? expiryDateUtc, int days)
    {
        var daysUntilExpiry = GetDaysUntilExpiry(expiryDateUtc);
        return daysUntilExpiry.HasValue && daysUntilExpiry.Value >= 0 && daysUntilExpiry.Value <= days;
    }

    private static int? GetDaysUntilExpiry(DateTime? expiryDateUtc)
    {
        if (!expiryDateUtc.HasValue)
        {
            return null;
        }

        return (expiryDateUtc.Value.Date - DateTime.UtcNow.Date).Days;
    }

    private static int CalculateProfileCompletionPercentage(PharmacyProfile pharmacy)
    {
        var total = 9;
        var completed = 0;

        if (!string.IsNullOrWhiteSpace(pharmacy.PharmacyName)) completed++;
        if (!string.IsNullOrWhiteSpace(pharmacy.LicenseNumber)) completed++;
        if (!string.IsNullOrWhiteSpace(pharmacy.City)) completed++;
        if (!string.IsNullOrWhiteSpace(pharmacy.Area)) completed++;
        if (!string.IsNullOrWhiteSpace(pharmacy.Address)) completed++;
        if (!string.IsNullOrWhiteSpace(pharmacy.Description)) completed++;
        if (!string.IsNullOrWhiteSpace(pharmacy.AppUser.PhoneNumber)) completed++;
        if (pharmacy.Latitude.HasValue && pharmacy.Longitude.HasValue) completed++;
        if (pharmacy.WorkingHours.Any()) completed++;

        return (int)Math.Round((completed / (double)total) * 100);
    }

    private static int ResolveVerificationRadius(double? accuracyMeters)
    {
        if (!accuracyMeters.HasValue)
        {
            return 150;
        }

        return Math.Clamp((int)Math.Ceiling(accuracyMeters.Value * 2), 75, 500);
    }

    private static string? BuildGoogleMapsUrl(string? placeId) =>
        string.IsNullOrWhiteSpace(placeId)
            ? null
            : $"https://www.google.com/maps/place/?q=place_id:{placeId}";
}
















