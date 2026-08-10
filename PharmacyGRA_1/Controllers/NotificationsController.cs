using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Notifications;
using PharmacyProjectGRA.Application.DTOs.Notifications;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController(INotificationService notificationService) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType(typeof(IReadOnlyList<NotificationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyNotifications([FromQuery] int take = 20, [FromQuery] bool unreadOnly = false, [FromQuery] string? type = null, CancellationToken cancellationToken = default) =>
        await ExecuteAsync(async () => Ok(await notificationService.GetMyNotificationsAsync(GetCurrentUserId(), take, unreadOnly, type, cancellationToken)));

    [HttpGet("me/summary")]
    [ProducesResponseType(typeof(NotificationSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMySummary(CancellationToken cancellationToken = default) =>
        await ExecuteAsync(async () => Ok(await notificationService.GetMySummaryAsync(GetCurrentUserId(), cancellationToken)));

    [HttpGet("me/unread-count")]
    [ProducesResponseType(typeof(UnreadNotificationCountDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken = default) =>
        await ExecuteAsync(async () => Ok(new UnreadNotificationCountDto
        {
            UnreadCount = await notificationService.GetUnreadCountAsync(GetCurrentUserId(), cancellationToken)
        }));

    [HttpPost("{notificationId:guid}/read")]
    [ProducesResponseType(typeof(NotificationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAsRead(Guid notificationId, CancellationToken cancellationToken = default) =>
        await ExecuteAsync(async () => Ok(await notificationService.MarkAsReadAsync(GetCurrentUserId(), notificationId, cancellationToken)));

    [HttpPost("me/read-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken = default) =>
        await ExecuteAsync(async () => Ok(new
        {
            updatedCount = await notificationService.MarkAllAsReadAsync(GetCurrentUserId(), cancellationToken)
        }));

    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { error = ex.Message });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userId, out var parsedUserId)
            ? parsedUserId
            : throw new UnauthorizedAccessException("Authenticated user identifier is missing.");
    }
}
