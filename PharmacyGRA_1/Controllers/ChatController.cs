using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Chat;
using PharmacyProjectGRA.Application.DTOs.Chat;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = ApplicationRoles.User)]
public class ChatController(IChatBotService chatBotService) : ControllerBase
{
    [HttpGet("sessions")]
    [ProducesResponseType(typeof(IReadOnlyList<ChatSessionSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMySessions([FromQuery] int take = 20, CancellationToken cancellationToken = default) =>
        await ExecuteAsync(async () =>
        {
            var sessions = await chatBotService.GetMySessionsAsync(GetCurrentUserId(), take, cancellationToken);
            return Ok(sessions);
        });

    [HttpPost("sessions")]
    [ProducesResponseType(typeof(ChatSessionDetailsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> StartSession([FromBody] StartChatSessionRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var session = await chatBotService.StartSessionAsync(GetCurrentUserId(), request, cancellationToken);
            return Ok(session);
        });

    [HttpGet("sessions/{sessionId:guid}")]
    [ProducesResponseType(typeof(ChatSessionDetailsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSession(Guid sessionId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var session = await chatBotService.GetSessionAsync(GetCurrentUserId(), sessionId, cancellationToken);
            return Ok(session);
        });

    [HttpPost("sessions/{sessionId:guid}/messages")]
    [ProducesResponseType(typeof(ChatBotReplyDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SendMessage(Guid sessionId, [FromBody] SendChatMessageRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var reply = await chatBotService.SendMessageAsync(GetCurrentUserId(), sessionId, request, cancellationToken);
            return Ok(reply);
        });

    [HttpPost("sessions/{sessionId:guid}/end")]
    [ProducesResponseType(typeof(ChatSessionDetailsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> EndSession(Guid sessionId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var session = await chatBotService.EndSessionAsync(GetCurrentUserId(), sessionId, cancellationToken);
            return Ok(session);
        });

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
