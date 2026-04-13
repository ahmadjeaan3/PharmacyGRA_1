using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Users;
using PharmacyProjectGRA.Application.DTOs.Users;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController(IUserFeaturesService userFeaturesService) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var profile = await userFeaturesService.GetProfileAsync(GetCurrentUserId(), cancellationToken);
            return Ok(profile);
        });

    [HttpPut("me/location")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateLocation([FromBody] UserLocationUpdateRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var profile = await userFeaturesService.UpdateLocationAsync(GetCurrentUserId(), request, cancellationToken);
            return Ok(profile);
        });

    [HttpPost("me/search-medicines")]
    [ProducesResponseType(typeof(IReadOnlyList<NearbyMedicineResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchMedicines([FromBody] UserMedicineSearchRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var results = await userFeaturesService.SearchMedicinesAsync(GetCurrentUserId(), request, cancellationToken);
            return Ok(results);
        });

    [HttpGet("me/nearest-pharmacies")]
    [ProducesResponseType(typeof(IReadOnlyList<UserPharmacySummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNearestPharmacies([FromQuery] UserNearbyPharmaciesRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var results = await userFeaturesService.GetNearestPharmaciesAsync(GetCurrentUserId(), request, cancellationToken);
            return Ok(results);
        });

    [HttpGet("me/pharmacies/{pharmacyId:guid}")]
    [ProducesResponseType(typeof(UserPharmacyDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPharmacyDetails(
        Guid pharmacyId,
        [FromQuery] double? latitude,
        [FromQuery] double? longitude,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var details = await userFeaturesService.GetPharmacyDetailsAsync(
                GetCurrentUserId(),
                pharmacyId,
                latitude,
                longitude,
                cancellationToken);

            return details is null ? NotFound() : Ok(details);
        });

    [HttpPost("me/pharmacies/{pharmacyId:guid}/rating")]
    [ProducesResponseType(typeof(PharmacyRatingResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> RatePharmacy(Guid pharmacyId, [FromBody] RatePharmacyRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var result = await userFeaturesService.RatePharmacyAsync(GetCurrentUserId(), pharmacyId, request, cancellationToken);
            return Ok(result);
        });

    [HttpGet("me/search-history")]
    [ProducesResponseType(typeof(IReadOnlyList<UserSearchHistoryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSearchHistory([FromQuery] int take = 20, CancellationToken cancellationToken = default) =>
        await ExecuteAsync(async () =>
        {
            var history = await userFeaturesService.GetSearchHistoryAsync(GetCurrentUserId(), take, cancellationToken);
            return Ok(history);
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
