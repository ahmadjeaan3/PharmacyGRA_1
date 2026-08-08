using PharmacyProjectGRA.Application.Common;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Users;

namespace PharmacyProjectGRA.Application.Abstractions.Pharmacies;

public interface IPharmacyManagementService
{
    Task<PharmacyDashboardDto> GetMyPharmacyAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<PharmacyDashboardDto> UpdateMyProfileAsync(Guid userId, UpdatePharmacyProfileRequest request, CancellationToken cancellationToken = default);
    Task<PharmacyDashboardDto> UpdateMyLocationAsync(Guid userId, UpdatePharmacyLocationRequest request, CancellationToken cancellationToken = default);
    Task<PharmacyDashboardDto> LinkMyLocationAsync(Guid userId, LinkPharmacyLocationRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PharmacyLocationCandidateDto>> GetLocationCandidatesAsync(Guid userId, PharmacyLocationCandidatesRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PharmacyWorkingPeriodDto>> GetMyWorkingHoursAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PharmacyWorkingPeriodDto>> ReplaceMyWorkingHoursAsync(Guid userId, UpdatePharmacyWorkingHoursRequest request, CancellationToken cancellationToken = default);
    Task<PharmacyOpenStatusDto> GetMyOpenStatusAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PharmacyInventoryItemDto>> GetMyAvailableMedicinesAsync(Guid userId, PharmacyInventoryQueryRequest request, CancellationToken cancellationToken = default);
    Task<PharmacyInventoryItemDto> AddMedicineAsync(Guid userId, UpsertPharmacyInventoryRequest request, CancellationToken cancellationToken = default);
    Task<PharmacyInventoryItemDto> AddManualMedicineAsync(Guid userId, CreateManualPharmacyMedicineRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PharmacyInventoryItemDto>> AddMedicinesBatchAsync(Guid userId, AddPharmacyInventoryBatchRequest request, CancellationToken cancellationToken = default);
    Task<PharmacyInventoryItemDto> UpdateMedicineAsync(Guid userId, Guid inventoryItemId, UpdatePharmacyInventoryItemRequest request, CancellationToken cancellationToken = default);
    Task RemoveMedicineAsync(Guid userId, Guid inventoryItemId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PharmacyRequestSummaryDto>> GetMyRequestsAsync(Guid userId, PharmacyRequestQueryRequest request, CancellationToken cancellationToken = default);
    Task<PharmacyRequestDetailsDto> GetMyRequestByIdAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default);
    Task<PharmacyRequestDetailsDto> RespondToRequestAsync(Guid userId, Guid requestId, RespondToMedicineRequestRequest request, CancellationToken cancellationToken = default);
    Task<PharmacyRequestDetailsDto> ConfirmMedicinePickupAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default);
    Task<PagedResult<MedicineDto>> SearchCatalogMedicinesAsync(MedicineQueryRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserPharmacySummaryDto>> GetRegisteredNearbyAsync(double latitude, double longitude, int radiusInMeters, int take, CancellationToken cancellationToken = default);
    Task<UserPharmacyDetailsDto?> GetRegisteredDetailsAsync(Guid pharmacyId, double? latitude, double? longitude, Guid? currentUserId, CancellationToken cancellationToken = default);
}

