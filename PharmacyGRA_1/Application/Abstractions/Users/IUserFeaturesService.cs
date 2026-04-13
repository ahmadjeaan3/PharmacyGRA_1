using PharmacyProjectGRA.Application.DTOs.Users;

namespace PharmacyProjectGRA.Application.Abstractions.Users;

public interface IUserFeaturesService
{
    Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateLocationAsync(Guid userId, UserLocationUpdateRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NearbyMedicineResultDto>> SearchMedicinesAsync(Guid userId, UserMedicineSearchRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserPharmacySummaryDto>> GetNearestPharmaciesAsync(Guid userId, UserNearbyPharmaciesRequest request, CancellationToken cancellationToken = default);
    Task<UserPharmacyDetailsDto?> GetPharmacyDetailsAsync(Guid userId, Guid pharmacyId, double? latitude, double? longitude, CancellationToken cancellationToken = default);
    Task<PharmacyRatingResultDto> RatePharmacyAsync(Guid userId, Guid pharmacyId, RatePharmacyRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserSearchHistoryDto>> GetSearchHistoryAsync(Guid userId, int take, CancellationToken cancellationToken = default);
}
