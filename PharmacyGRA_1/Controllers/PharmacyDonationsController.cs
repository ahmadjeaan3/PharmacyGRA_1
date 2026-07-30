using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Donations;
using PharmacyProjectGRA.Application.DTOs.Donations;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/pharmacy/donations")]
[Authorize(Roles = "Pharmacy")]
public class PharmacyDonationsController(IDonationNetworkService donationNetworkService) : ControllerBase
{
    [HttpGet("offers")]
    public async Task<IActionResult> GetOffers([FromQuery] DonationOfferQueryRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await donationNetworkService.GetPharmacyDonationOffersAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpPut("offers/{offerId:guid}/review")]
    public async Task<IActionResult> ReviewOffer(Guid offerId, [FromBody] PharmacyDonationReviewRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await donationNetworkService.ReviewDonationOfferByPharmacyAsync(GetCurrentUserId(), offerId, request, cancellationToken)));

    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        catch (UnauthorizedAccessException ex) { return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message }); }
    }

    private Guid GetCurrentUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userId, out var parsedUserId)
            ? parsedUserId
            : throw new UnauthorizedAccessException("Authenticated user identifier is missing.");
    }
}
