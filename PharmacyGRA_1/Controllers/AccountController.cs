using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Account;
using PharmacyProjectGRA.Application.DTOs.Account;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/account")]
[Authorize]
public class AccountController(IAccountService accountService) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType(typeof(AccountProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await accountService.GetProfileAsync(GetCurrentUserId(), cancellationToken)));

    [HttpPut("me/profile")]
    [ProducesResponseType(typeof(AccountProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateAccountProfileRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await accountService.UpdateProfileAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpPut("me/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            await accountService.ChangePasswordAsync(GetCurrentUserId(), request, cancellationToken);
            return NoContent();
        });

    [HttpPut("me/avatar")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(AccountProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateAvatar(
        [FromForm] UpdateAvatarRequest request,
        CancellationToken cancellationToken)
    {
        var image = request.Image;
        if (image.Length == 0 || image.Length > 5 * 1024 * 1024)
            return BadRequest(new { error = "Image size must be between 1 byte and 5 MB." });

        var allowedTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg", "image/png", "image/webp"
        };
        if (!allowedTypes.Contains(image.ContentType))
            return BadRequest(new { error = "Only JPG, PNG, and WebP images are allowed." });

        await using var stream = image.OpenReadStream();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        return await ExecuteAsync(async () => Ok(await accountService.UpdateProfileImageAsync(
            GetCurrentUserId(),
            buffer.ToArray(),
            image.ContentType,
            cancellationToken)));
    }

    [HttpDelete("me/avatar")]
    [ProducesResponseType(typeof(AccountProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteAvatar(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await accountService.DeleteProfileImageAsync(
            GetCurrentUserId(), cancellationToken)));

    [AllowAnonymous]
    [HttpGet("avatar/{userId:guid}")]
    [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> GetAvatar(Guid userId, CancellationToken cancellationToken)
    {
        var image = await accountService.GetProfileImageAsync(userId, cancellationToken);
        return image.HasValue
            ? File(image.Value.Data, image.Value.ContentType)
            : NotFound();
    }

    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        catch (UnauthorizedAccessException ex) { return Unauthorized(new { error = ex.Message }); }
    }

    private Guid GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new UnauthorizedAccessException("Authenticated user identifier is missing.");
    }
}

public sealed class UpdateAvatarRequest
{
    public required IFormFile Image { get; init; }
}
