namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserPharmacyDetailsDto
{
    public UserPharmacySummaryDto Pharmacy { get; set; } = new();
    public IReadOnlyList<WorkingHourDto> WorkingHours { get; set; } = [];
    public IReadOnlyList<PharmacyProjectGRA.Application.DTOs.Pharmacies.PharmacyInventoryItemDto> AvailableMedicines { get; set; } = [];
    public int AvailableMedicinesCount { get; set; }
    public int TotalInventoryItems { get; set; }
    public int? CurrentUserRating { get; set; }
    public string? CurrentUserComment { get; set; }
}
