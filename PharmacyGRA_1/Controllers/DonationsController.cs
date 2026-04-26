using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Donations;
using PharmacyProjectGRA.Application.DTOs.Donations;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/donations")]
[Authorize(Roles = "User")]
public class DonationsController(IDonationNetworkService donationNetworkService) : ControllerBase
{
    [HttpPost("offers")]
    public async Task<IActionResult> CreateDonationOffer([FromBody] CreateMedicineDonationOfferRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await donationNetworkService.CreateDonationOfferAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpGet("my/offers")]
    public async Task<IActionResult> GetMyDonationOffers([FromQuery] DonationOfferQueryRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await donationNetworkService.GetMyDonationOffersAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpPost("assistance-requests")]
    public async Task<IActionResult> CreateAssistanceRequest([FromBody] CreateMedicineAssistanceRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await donationNetworkService.CreateAssistanceRequestAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpGet("my/assistance-requests")]
    public async Task<IActionResult> GetMyAssistanceRequests([FromQuery] MedicineAssistanceRequestQueryRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await donationNetworkService.GetMyAssistanceRequestsAsync(GetCurrentUserId(), request, cancellationToken)));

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
