using PharmacyProjectGRA.Application.DTOs.Admin;
using PharmacyProjectGRA.Application.DTOs.Organizations;
namespace PharmacyProjectGRA.Application.Abstractions.Admin;

public interface IAdminManagementService
{
    Task<IReadOnlyList<AdminPharmacyDto>> GetPendingPharmaciesAsync(CancellationToken cancellationToken = default);
    Task<AdminPharmacyDto> UpdatePharmacyApprovalAsync(Guid pharmacyId, UpdatePharmacyApprovalRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminOrganizationDto>> GetPendingOrganizationsAsync(CancellationToken cancellationToken = default);
    Task<AdminOrganizationDto> UpdateOrganizationApprovalAsync(Guid organizationId, UpdateOrganizationApprovalRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminWarehouseDto>> GetPendingWarehousesAsync(CancellationToken cancellationToken = default);
    Task<AdminWarehouseDto> UpdateWarehouseApprovalAsync(Guid warehouseId, UpdateWarehouseApprovalRequest request, CancellationToken cancellationToken = default);
    Task<AdminOrganizationVerificationDto> GetOrganizationVerificationAsync(Guid organizationId, CancellationToken cancellationToken = default);
    Task<AdminOrganizationVerificationDto> ReviewOrganizationVerificationAsync(Guid organizationId, ReviewOrganizationVerificationRequest request, CancellationToken cancellationToken = default);
    Task<OrganizationVerificationDocumentFileDto> GetOrganizationVerificationDocumentAsync(Guid organizationId, Guid documentId, CancellationToken cancellationToken = default);
}
