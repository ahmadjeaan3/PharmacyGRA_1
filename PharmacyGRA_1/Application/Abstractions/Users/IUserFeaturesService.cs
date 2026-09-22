using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Application.DTOs.Intelligence;

namespace PharmacyProjectGRA.Application.Abstractions.Users;

public interface IUserFeaturesService
{
    Task<UserProfileDto> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<UserMedicalProfileDto> GetMedicalProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<UserMedicalProfileDto> UpsertMedicalProfileAsync(
        Guid userId,
        UpdateUserMedicalProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<UserHealthCardDto> GetHealthCardAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<UserProfileDto> UpdateLocationAsync(
        Guid userId,
        UserLocationUpdateRequest request,
        CancellationToken cancellationToken = default);

    Task<UserDashboardDto> GetDashboardAsync(
        Guid userId,
        UserNearbyPharmaciesRequest request,
        CancellationToken cancellationToken = default);

    Task<UserLocationContextDto> GetLocationContextAsync(
        Guid userId,
        UserNearbyPharmaciesRequest request,
        CancellationToken cancellationToken = default);

    Task<UserNearestPharmacyRouteDto> GetNearestPharmacyRouteAsync(
        Guid userId,
        UserNearestPharmacyRouteRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NearbyMedicineResultDto>> SearchMedicinesAsync(
        Guid userId,
        UserMedicineSearchRequest request,
        CancellationToken cancellationToken = default);

    Task<DrugSearchResponseDto?> GetMedicineSearchSuggestionsAsync(
        string query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PopularMedicineDto>> GetPopularMedicinesAsync(
        int take,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserPharmacySummaryDto>> GetNearestPharmaciesAsync(
        Guid userId,
        UserNearbyPharmaciesRequest request,
        CancellationToken cancellationToken = default);

    Task<UserPharmacyDetailsDto?> GetPharmacyDetailsAsync(
        Guid userId,
        Guid pharmacyId,
        double? latitude,
        double? longitude,
        CancellationToken cancellationToken = default);

    Task<PharmacyRatingResultDto> RatePharmacyAsync(
        Guid userId,
        Guid pharmacyId,
        RatePharmacyRequest request,
        CancellationToken cancellationToken = default);

    Task<UserMedicineRequestResultDto> CreateMedicineRequestAsync(
        Guid userId,
        Guid pharmacyId,
        CreateMedicineRequestToPharmacyRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserMedicineRequestSummaryDto>> GetMyMedicineRequestsAsync(
        Guid userId,
        UserMedicineRequestQueryRequest request,
        CancellationToken cancellationToken = default);

    Task<UserMedicineRequestDetailsDto> GetMyMedicineRequestByIdAsync(
        Guid userId,
        Guid requestId,
        CancellationToken cancellationToken = default);

    Task<UserMedicineRequestDetailsDto> CancelMedicineRequestAsync(
        Guid userId,
        Guid requestId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserSearchHistoryDto>> GetSearchHistoryAsync(
        Guid userId,
        int take,
        CancellationToken cancellationToken = default);

    Task DeleteSearchHistoryItemAsync(
        Guid userId,
        Guid historyId,
        CancellationToken cancellationToken = default);

    Task ClearSearchHistoryAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
