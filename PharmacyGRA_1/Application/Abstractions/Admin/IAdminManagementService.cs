using PharmacyProjectGRA.Application.DTOs.Admin;

namespace PharmacyProjectGRA.Application.Abstractions.Admin;

public interface IAdminManagementService
{
    Task<IReadOnlyList<AdminPharmacyDto>> GetPendingPharmaciesAsync(CancellationToken cancellationToken = default);
    Task<AdminPharmacyDto> UpdatePharmacyApprovalAsync(Guid pharmacyId, UpdatePharmacyApprovalRequest request, CancellationToken cancellationToken = default);
}
