using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Application.DTOs.Intelligence;

namespace PharmacyProjectGRA.Application.Abstractions.Search;

public interface ISearchService
{
    Task<UserLocationContextDto> GetLocationContextAsync(Guid userId, UserNearbyPharmaciesRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NearbyMedicineResultDto>> SearchMedicinesAsync(Guid userId, UserMedicineSearchRequest request, CancellationToken cancellationToken = default);
    Task<DrugSearchResponseDto?> GetMedicineSearchSuggestionsAsync(string query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserPharmacySummaryDto>> GetNearestPharmaciesAsync(Guid userId, UserNearbyPharmaciesRequest request, CancellationToken cancellationToken = default);
}
