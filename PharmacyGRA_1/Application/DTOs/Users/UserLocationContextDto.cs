namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserLocationContextDto
{
    public Guid UserId { get; set; }
    public bool HasSavedLocation { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? AccuracyMeters { get; set; }
    public string LocationSource { get; set; } = string.Empty;
    public DateTime? LastLocationUpdatedAtUtc { get; set; }
    public int RadiusInMeters { get; set; }
    public int RegisteredCount { get; set; }
    public int ExternalCount { get; set; }
    public bool UsedExternalFallback { get; set; }
    public IReadOnlyList<UserPharmacySummaryDto> RegisteredNearbyPharmacies { get; set; } = [];
    public IReadOnlyList<UserNearbyPharmacyMapItemDto> ExternalNearbyPharmacies { get; set; } = [];
    public IReadOnlyList<UserNearbyPharmacyMapItemDto> MapMarkers { get; set; } = [];
}
