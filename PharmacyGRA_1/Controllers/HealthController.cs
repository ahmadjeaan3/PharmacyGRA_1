using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/health")]
[AllowAnonymous]
public sealed class HealthController(PharmacyDbContext dbContext) : ControllerBase
{
    [HttpGet("live")]
    public IActionResult Live() => Ok(new { status = "ok" });

    [HttpGet("ready")]
    public async Task<IActionResult> Ready(CancellationToken cancellationToken)
    {
        var databaseReady = await dbContext.Database.CanConnectAsync(cancellationToken);
        return databaseReady
            ? Ok(new { status = "ready", database = "connected" })
            : StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                status = "not_ready",
                database = "unavailable"
            });
    }
}
