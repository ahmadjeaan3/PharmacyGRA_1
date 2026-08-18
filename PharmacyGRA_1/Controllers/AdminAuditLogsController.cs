using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/admin/audit-logs")]
[Authorize(Roles = "Admin")]
public sealed class AdminAuditLogsController(PharmacyDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] string? search,
        [FromQuery] string? area,
        [FromQuery] string? action,
        [FromQuery] string? role,
        [FromQuery] bool? success,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 10, 100);

        var query = context.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x =>
                (x.UserName != null && x.UserName.Contains(search)) ||
                x.Path.Contains(search) || x.Area.Contains(search));
        if (!string.IsNullOrWhiteSpace(area)) query = query.Where(x => x.Area == area);
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(x => x.Action == action);
        if (!string.IsNullOrWhiteSpace(role)) query = query.Where(x => x.UserRole == role);
        if (success.HasValue) query = query.Where(x => x.IsSuccess == success.Value);
        if (fromUtc.HasValue) query = query.Where(x => x.CreatedAtUtc >= fromUtc.Value);
        if (toUtc.HasValue) query = query.Where(x => x.CreatedAtUtc <= toUtc.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new
            {
                x.Id, x.UserId, x.UserName, x.UserRole, x.Action, x.Area,
                x.HttpMethod, x.Path, x.StatusCode, x.IsSuccess, x.IpAddress,
                x.UserAgent, x.DurationMs, x.CreatedAtUtc
            }).ToListAsync(cancellationToken);

        var areas = await context.AuditLogs.AsNoTracking().Select(x => x.Area)
            .Distinct().OrderBy(x => x).ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            totalCount,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
            areas
        });
    }
}
