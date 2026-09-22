using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PharmacyProjectGRA.Application.Abstractions.Users;
using PharmacyProjectGRA.Application.DTOs.Intelligence;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = ApplicationRoles.User)]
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

    [HttpGet("me/medical-profile")]
    [ProducesResponseType(typeof(UserMedicalProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMedicalProfile(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var profile = await userFeaturesService.GetMedicalProfileAsync(GetCurrentUserId(), cancellationToken);
            return Ok(profile);
        });

    [HttpPut("me/medical-profile")]
    [ProducesResponseType(typeof(UserMedicalProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateMedicalProfile([FromBody] UpdateUserMedicalProfileRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var profile = await userFeaturesService.UpsertMedicalProfileAsync(GetCurrentUserId(), request, cancellationToken);
            return Ok(profile);
        });

    [HttpGet("me/health-card")]
    [ProducesResponseType(typeof(UserHealthCardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHealthCard(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var card = await userFeaturesService.GetHealthCardAsync(GetCurrentUserId(), cancellationToken);
            return Ok(card);
        });

    [HttpGet("me/dashboard")]
    [ProducesResponseType(typeof(UserDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard([FromQuery] UserNearbyPharmaciesRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var dashboard = await userFeaturesService.GetDashboardAsync(GetCurrentUserId(), request, cancellationToken);
            return Ok(dashboard);
        });

    [HttpPut("me/location")]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateLocation([FromBody] UserLocationUpdateRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var profile = await userFeaturesService.UpdateLocationAsync(GetCurrentUserId(), request, cancellationToken);
            return Ok(profile);
        });

    [HttpGet("me/location-context")]
    [ProducesResponseType(typeof(UserLocationContextDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLocationContext([FromQuery] UserNearbyPharmaciesRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var result = await userFeaturesService.GetLocationContextAsync(GetCurrentUserId(), request, cancellationToken);
            return Ok(result);
        });

    [HttpGet("me/nearest-pharmacy-route")]
    [EnableRateLimiting("Routing")]
    [ProducesResponseType(typeof(UserNearestPharmacyRouteDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNearestPharmacyRoute(
        [FromQuery] UserNearestPharmacyRouteRequest request,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var route = await userFeaturesService.GetNearestPharmacyRouteAsync(
                GetCurrentUserId(),
                request,
                cancellationToken);
            return Ok(route);
        });

    [HttpPost("me/search-medicines")]
    [ProducesResponseType(typeof(IReadOnlyList<NearbyMedicineResultDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchMedicines([FromBody] UserMedicineSearchRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var results = await userFeaturesService.SearchMedicinesAsync(GetCurrentUserId(), request, cancellationToken);
            return Ok(results);
        });

    [HttpGet("me/medicine-search-suggestions")]
    [ProducesResponseType(typeof(DrugSearchResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> GetMedicineSearchSuggestions(
        [FromQuery] string query,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 2)
            {
                return NoContent();
            }

            var result = await userFeaturesService.GetMedicineSearchSuggestionsAsync(
                query.Trim(),
                cancellationToken);
            return result is null ? NoContent() : Ok(result);
        });

    [HttpGet("me/popular-medicines")]
    [ProducesResponseType(typeof(IReadOnlyList<PopularMedicineDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPopularMedicines(
        [FromQuery] int take = 5,
        CancellationToken cancellationToken = default) =>
        await ExecuteAsync(async () =>
        {
            var results = await userFeaturesService.GetPopularMedicinesAsync(
                take,
                cancellationToken);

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

    [HttpPost("me/pharmacies/{pharmacyId:guid}/medicine-requests")]
    [ProducesResponseType(typeof(UserMedicineRequestResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateMedicineRequest(Guid pharmacyId, [FromBody] CreateMedicineRequestToPharmacyRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var result = await userFeaturesService.CreateMedicineRequestAsync(GetCurrentUserId(), pharmacyId, request, cancellationToken);
            return Ok(result);
        });

    [HttpGet("me/medicine-requests")]
    [ProducesResponseType(typeof(IReadOnlyList<UserMedicineRequestSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyMedicineRequests([FromQuery] UserMedicineRequestQueryRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var results = await userFeaturesService.GetMyMedicineRequestsAsync(GetCurrentUserId(), request, cancellationToken);
            return Ok(results);
        });

    [HttpGet("me/medicine-requests/{requestId:guid}")]
    [ProducesResponseType(typeof(UserMedicineRequestDetailsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyMedicineRequest(Guid requestId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var result = await userFeaturesService.GetMyMedicineRequestByIdAsync(GetCurrentUserId(), requestId, cancellationToken);
            return Ok(result);
        });

    [HttpPost("me/medicine-requests/{requestId:guid}/cancel")]
    [ProducesResponseType(typeof(UserMedicineRequestDetailsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> CancelMedicineRequest(Guid requestId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var result = await userFeaturesService.CancelMedicineRequestAsync(GetCurrentUserId(), requestId, cancellationToken);
            return Ok(result);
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

    [HttpDelete("me/search-history/{historyId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSearchHistoryItem(Guid historyId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            await userFeaturesService.DeleteSearchHistoryItemAsync(GetCurrentUserId(), historyId, cancellationToken);
            return NoContent();
        });

    [HttpDelete("me/search-history")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ClearSearchHistory(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            await userFeaturesService.ClearSearchHistoryAsync(GetCurrentUserId(), cancellationToken);
            return NoContent();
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
