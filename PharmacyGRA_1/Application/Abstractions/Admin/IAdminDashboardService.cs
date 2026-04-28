using PharmacyProjectGRA.Application.DTOs.Admin;

namespace PharmacyProjectGRA.Application.Abstractions.Admin;

public interface IAdminDashboardService
{
    Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
}
