using PharmacyProjectGRA.Application.DTOs.Sos;

namespace PharmacyProjectGRA.Application.Abstractions.Sos;

public interface IUrgentMedicineRequestService
{
    Task<UrgentMedicineCreateResultDto> CreateForUserAsync(Guid userId, CreateUrgentMedicineRequest request, CancellationToken cancellationToken = default);
    Task<GuestUrgentMedicineCreateResultDto> CreateGuestAsync(CreateGuestUrgentMedicineRequest request, CancellationToken cancellationToken = default);
    Task<GuestUrgentMedicineTrackingDto> TrackGuestAsync(string trackingToken, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UrgentMedicineRequestDto>> GetMineAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UrgentMedicineRequestDto>> GetNearbyAsync(Guid pharmacyUserId, string? status, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UrgentMedicineRequestDto>> GetAdminAsync(string? status, CancellationToken cancellationToken = default);
    Task<UrgentMedicineRequestDto> UpdateStatusAsync(Guid actorUserId, bool isAdmin, Guid requestId, UpdateUrgentMedicineStatus request, CancellationToken cancellationToken = default);
}
