using PharmacyProjectGRA.Application.DTOs.Admin;
namespace PharmacyProjectGRA.Application.Abstractions.Admin;
public interface IAdminManagementService
{
    Task<IReadOnlyList<AdminPharmacyDto>> GetPendingPharmaciesAsync(CancellationToken cancellationToken = default);
    Task<AdminPharmacyDto> UpdatePharmacyApprovalAsync(Guid pharmacyId, UpdatePharmacyApprovalRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminOrganizationDto>> GetPendingOrganizationsAsync(CancellationToken cancellationToken = default);
    Task<AdminOrganizationDto> UpdateOrganizationApprovalAsync(Guid organizationId, UpdateOrganizationApprovalRequest request, CancellationToken cancellationToken = default);
}
