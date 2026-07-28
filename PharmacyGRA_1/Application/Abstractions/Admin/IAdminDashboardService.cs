using PharmacyProjectGRA.Application.DTOs.Admin;

namespace PharmacyProjectGRA.Application.Abstractions.Admin;

public interface IAdminDashboardService
{
    Task<AdminDashboardDto> GetDashboardAsync(int days = 7, CancellationToken cancellationToken = default);
}
