namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class PharmacyDashboardDto
{
    public Guid PharmacyId { get; set; }
    public string PharmacyName { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? PhoneNumber { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public bool HasLocation { get; set; }
    public string? ExternalPlaceId { get; set; }
    public DateTime? LocationSyncedAtUtc { get; set; }
    public string LocationSource { get; set; } = string.Empty;
    public bool IsLocationVerified { get; set; }
    public double? LocationAccuracyMeters { get; set; }
    public DateTime? LocationVerifiedAtUtc { get; set; }
    public string? LocationGoogleMapsUrl { get; set; }
    public string TimeZoneId { get; set; } = string.Empty;
    public bool HasDeliveryService { get; set; }
    public bool IsApproved { get; set; }
    public string? LicenseVerificationStatus { get; set; }
    public double? LicenseVerificationMatchScore { get; set; }
    public bool? IsLicenseNameMatch { get; set; }
    public DateTime? LicenseVerificationSubmittedAtUtc { get; set; }
    public DateTime? LicenseVerificationProcessedAtUtc { get; set; }
    public bool IsOpenNow { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public double AverageRating { get; set; }
    public int RatingsCount { get; set; }
    public int InventoryItemsCount { get; set; }
    public int AvailableMedicinesCount { get; set; }
    public int InStockCount { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int ExpiredCount { get; set; }
    public int ExpiringSoonCount { get; set; }
    public int PendingRequestsCount { get; set; }
    public int ActiveRequestsCount { get; set; }
    public bool HasWorkingHoursConfigured { get; set; }
    public int ProfileCompletionPercentage { get; set; }
    public IReadOnlyList<PharmacyDashboardInventoryAlertDto> ExpiringSoonItems { get; set; } = [];
    public IReadOnlyList<PharmacyDashboardInventoryAlertDto> ExpiredItems { get; set; } = [];
    public IReadOnlyList<PharmacyDashboardInventoryAlertDto> LowStockItems { get; set; } = [];
}
