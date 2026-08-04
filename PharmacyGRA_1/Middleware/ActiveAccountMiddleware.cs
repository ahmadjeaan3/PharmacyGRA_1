using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Api.Middleware;

public sealed class ActiveAccountMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, PharmacyDbContext db)
    {

        if (context.User.Identity?.IsAuthenticated == true &&
            Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            var isActive = await db.Users.AsNoTracking()
                .Where(x => x.Id == userId)
                .Select(x => (bool?)x.IsActive)
                .SingleOrDefaultAsync(context.RequestAborted);
            if (isActive != true)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "This account is suspended or no longer available."
                }, context.RequestAborted);
                return;
            }
        }
        await next(context);
    }
}
