using System.Diagnostics;
using System.Security.Claims;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Api.Middleware;

public sealed class AuditLogMiddleware(
    RequestDelegate next,
    IServiceScopeFactory scopeFactory,
    ILogger<AuditLogMiddleware> logger)
{
    private static readonly HashSet<string> AuditedMethods =
        new(StringComparer.OrdinalIgnoreCase) { "POST", "PUT", "PATCH", "DELETE" };

    public async Task InvokeAsync(HttpContext context)
    {
        if (!AuditedMethods.Contains(context.Request.Method) ||
            context.Request.Path.StartsWithSegments("/api/admin/audit-logs"))
        {
            await next(context);
            return;
        }

        var timer = Stopwatch.StartNew();
        Exception? failure = null;
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            failure = exception;
            throw;
        }
        finally
        {
            timer.Stop();
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();
                var userIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? context.User.FindFirstValue("sub");
                var statusCode = failure is null ? context.Response.StatusCode : 500;
                db.AuditLogs.Add(new AuditLog
                {
                    UserId = Guid.TryParse(userIdValue, out var userId) ? userId : null,
                    UserName = context.User.Identity?.Name
                        ?? context.User.FindFirstValue(ClaimTypes.Email),
                    UserRole = context.User.FindFirstValue(ClaimTypes.Role),
                    Action = ResolveAction(context.Request.Method),
                    Area = ResolveArea(context.Request.Path),
                    HttpMethod = context.Request.Method,
                    Path = context.Request.Path.Value ?? "/",
                    StatusCode = statusCode,
                    IsSuccess = statusCode is >= 200 and < 400,
                    IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = context.Request.Headers.UserAgent.ToString()[..Math.Min(
                        context.Request.Headers.UserAgent.ToString().Length, 500)],
                    DurationMs = timer.ElapsedMilliseconds,
                    CreatedAtUtc = DateTime.UtcNow
                });
                await db.SaveChangesAsync(CancellationToken.None);
            }
            catch (Exception auditException)
            {
                logger.LogError(auditException, "Failed to persist audit log for {Method} {Path}",
                    context.Request.Method, context.Request.Path);
            }
        }
    }

    private static string ResolveAction(string method) => method.ToUpperInvariant() switch
    {
        "POST" => "Create",
        "PUT" => "Update",
        "PATCH" => "Update",
        "DELETE" => "Delete",
        _ => "Other"
    };

    private static string ResolveArea(PathString path)
    {
        var segments = path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? [];
        if (segments.Length < 2) return "System";
        return segments[1].ToLowerInvariant() switch
        {
            "auth" => "Authentication",
            "pharmacy" or "pharmacies" => "Pharmacies",
            "users" => "Users",
            "organizations" or "organization" => "Organizations",
            "donations" => "Donations",
            "medicines" => "Medicines",
            "prescriptions" => "Prescriptions",
            "supply-chain" => "SupplyChain",
            "admin" => "Administration",
            "account" => "Accounts",
            "chat" => "Chat",
            _ => segments[1]
        };
    }
}
