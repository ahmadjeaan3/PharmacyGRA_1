using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PharmacyProjectGRA.Application.Abstractions.Sos;
using PharmacyProjectGRA.Application.DTOs.Sos;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/sos")]
[Authorize]
public sealed class SosController(IUrgentMedicineRequestService service) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "User")]
    public async Task<ActionResult<UrgentMedicineCreateResultDto>> Create(
        CreateUrgentMedicineRequest request,
        CancellationToken cancellationToken) =>
        Ok(await service.CreateForUserAsync(CurrentUserId(), request, cancellationToken));

    [AllowAnonymous]
    [EnableRateLimiting("PublicUrgentRequest")]
    [HttpPost("guest")]
    public async Task<ActionResult<GuestUrgentMedicineCreateResultDto>> CreateGuest(
        CreateGuestUrgentMedicineRequest request,
        CancellationToken cancellationToken) =>
        Ok(await service.CreateGuestAsync(request, cancellationToken));

    [AllowAnonymous]
    [EnableRateLimiting("PublicUrgentTracking")]
    [HttpGet("guest/{trackingToken}")]
    public async Task<ActionResult<GuestUrgentMedicineTrackingDto>> TrackGuest(
        string trackingToken,
        CancellationToken cancellationToken) =>
        Ok(await service.TrackGuestAsync(trackingToken, cancellationToken));

    [HttpGet("me")]
    [Authorize(Roles = "User")]
    public Task<IReadOnlyList<UrgentMedicineRequestDto>> Mine(CancellationToken cancellationToken) =>
        service.GetMineAsync(CurrentUserId(), cancellationToken);

    [HttpGet("nearby")]
    [Authorize(Roles = "Pharmacy")]
    public Task<IReadOnlyList<UrgentMedicineRequestDto>> Nearby(
        [FromQuery] string? status,
        CancellationToken cancellationToken) =>
        service.GetNearbyAsync(CurrentUserId(), status, cancellationToken);

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public Task<IReadOnlyList<UrgentMedicineRequestDto>> Admin(
        [FromQuery] string? status,
        CancellationToken cancellationToken) =>
        service.GetAdminAsync(status, cancellationToken);

    [HttpPut("{id:guid}/status")]
    [Authorize(Roles = "Admin,Pharmacy")]
    public async Task<ActionResult<UrgentMedicineRequestDto>> UpdateStatus(
        Guid id,
        UpdateUrgentMedicineStatus request,
        CancellationToken cancellationToken) =>
        Ok(await service.UpdateStatusAsync(CurrentUserId(), User.IsInRole("Admin"), id, request, cancellationToken));

    private Guid CurrentUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new UnauthorizedAccessException("Authenticated user identifier is missing.");
}
