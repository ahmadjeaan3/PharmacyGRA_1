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
    public string? ExternalPlaceId { get; set; }
    public DateTime? LocationSyncedAtUtc { get; set; }
    public string TimeZoneId { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public bool IsOpenNow { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public double AverageRating { get; set; }
    public int RatingsCount { get; set; }
    public int InventoryItemsCount { get; set; }
    public int AvailableMedicinesCount { get; set; }
}
