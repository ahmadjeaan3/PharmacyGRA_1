using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Common;

namespace PharmacyProjectGRA.Api.Infrastructure;

public sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            KeyNotFoundException or FileNotFoundException =>
                (StatusCodes.Status404NotFound, "Resource not found"),
            UnauthorizedAccessException =>
                (StatusCodes.Status401Unauthorized, "Authentication failed"),
            ForbiddenAccessException =>
                (StatusCodes.Status403Forbidden, "Access denied"),
            ConflictException =>
                (StatusCodes.Status409Conflict, "Resource conflict"),
            InvalidOperationException or ArgumentException =>
                (StatusCodes.Status400BadRequest, "Invalid request"),
            _ =>
                (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };

        if (statusCode >= 500)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(exception, "Request failed with status {StatusCode} for {Method} {Path}", statusCode, httpContext.Request.Method, httpContext.Request.Path);
        }

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = statusCode < 500 || environment.IsDevelopment() ? exception.Message : null,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
