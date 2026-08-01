using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Prescriptions;
using PharmacyProjectGRA.Application.DTOs.Prescriptions;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/prescriptions")]
[Authorize]
public class PrescriptionsController(IPrescriptionWorkflowService service) : ControllerBase
{
    [HttpPost("analyze")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Analyze([FromForm] AnalyzePrescriptionRequest request, CancellationToken cancellationToken)
    {
        var file = request.File;
        if (file is null || file.Length == 0) return BadRequest(new { error = "Prescription file is required." });
        try
        {
            await using var stream = file.OpenReadStream();
            return Ok(await service.AnalyzeAsync(UserId, stream, file.FileName, file.ContentType, cancellationToken));
        }
        catch (InvalidOperationException exception) { return BadRequest(new { error = exception.Message }); }
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken) =>
        Ok(await service.GetMineAsync(UserId, cancellationToken));

    [HttpGet("{orderId:guid}")]
    public async Task<IActionResult> Get(Guid orderId, CancellationToken cancellationToken)
    {
        try { return Ok(await service.GetMineByIdAsync(UserId, orderId, cancellationToken)); }
        catch (KeyNotFoundException exception) { return NotFound(new { error = exception.Message }); }
    }

    [HttpPost("{orderId:guid}/reserve")]
    public async Task<IActionResult> Reserve(Guid orderId, [FromBody] ReservePrescriptionRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await service.ReserveAsync(UserId, orderId, request, cancellationToken)); }
        catch (KeyNotFoundException exception) { return NotFound(new { error = exception.Message }); }
        catch (InvalidOperationException exception) { return BadRequest(new { error = exception.Message }); }
    }

    [HttpPost("{orderId:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid orderId, CancellationToken cancellationToken)
    {
        try { return Ok(await service.CancelAsync(UserId, orderId, cancellationToken)); }
        catch (Exception exception) when (exception is KeyNotFoundException or InvalidOperationException)
        { return BadRequest(new { error = exception.Message }); }
    }

    [HttpPost("{orderId:guid}/reminders")]
    public async Task<IActionResult> Reminders(Guid orderId, [FromBody] ActivatePrescriptionRemindersRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await service.ActivateRemindersAsync(UserId, orderId, request, cancellationToken)); }
        catch (Exception exception) when (exception is KeyNotFoundException or InvalidOperationException)
        { return BadRequest(new { error = exception.Message }); }
    }

    [HttpGet("pharmacy/orders")]
    [Authorize(Roles = ApplicationRoles.Pharmacy)]
    public async Task<IActionResult> PharmacyOrders(CancellationToken cancellationToken) =>
        Ok(await service.GetForPharmacyAsync(UserId, cancellationToken));

    [HttpPost("pharmacy/orders/{orderId:guid}/status")]
    [Authorize(Roles = ApplicationRoles.Pharmacy)]
    public async Task<IActionResult> UpdateStatus(Guid orderId, [FromBody] UpdatePrescriptionStatusRequest request, CancellationToken cancellationToken)
    {
        try { return Ok(await service.UpdateStatusAsync(UserId, orderId, request, cancellationToken)); }
        catch (Exception exception) when (exception is KeyNotFoundException or InvalidOperationException)
        { return BadRequest(new { error = exception.Message }); }
    }

    private Guid UserId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var value)
        ? value : throw new UnauthorizedAccessException("Authenticated user identifier is missing.");
}

public sealed class AnalyzePrescriptionRequest
{
    public required IFormFile File { get; init; }
}
