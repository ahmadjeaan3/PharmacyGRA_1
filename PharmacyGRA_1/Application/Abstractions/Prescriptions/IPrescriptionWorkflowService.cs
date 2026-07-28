using PharmacyProjectGRA.Application.DTOs.Prescriptions;

namespace PharmacyProjectGRA.Application.Abstractions.Prescriptions;

public interface IPrescriptionWorkflowService
{
    Task<PrescriptionOrderDto> AnalyzeAsync(Guid userId, Stream file, string fileName, string contentType, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PrescriptionOrderDto>> GetMineAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<PrescriptionOrderDto> GetMineByIdAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default);
    Task<PrescriptionOrderDto> ReserveAsync(Guid userId, Guid orderId, ReservePrescriptionRequest request, CancellationToken cancellationToken = default);
    Task<PrescriptionOrderDto> CancelAsync(Guid userId, Guid orderId, CancellationToken cancellationToken = default);
    Task<PrescriptionOrderDto> ActivateRemindersAsync(Guid userId, Guid orderId, ActivatePrescriptionRemindersRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PrescriptionOrderDto>> GetForPharmacyAsync(Guid pharmacyUserId, CancellationToken cancellationToken = default);
    Task<PrescriptionOrderDto> UpdateStatusAsync(Guid pharmacyUserId, Guid orderId, UpdatePrescriptionStatusRequest request, CancellationToken cancellationToken = default);
}
