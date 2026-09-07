using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Donations;
using PharmacyProjectGRA.Application.DTOs.Donations;
using PharmacyProjectGRA.Api.Contracts.Donations;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/donations")]
[Authorize(Roles = "User")]
public class DonationsController(
    IDonationNetworkService donationNetworkService,
    IValidator<CreateMedicineDonationOfferRequest> donationOfferValidator) : ControllerBase
{
    [HttpGet("verification-pharmacies")]
    public async Task<IActionResult> GetVerificationPharmacies(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await donationNetworkService.GetVerificationPharmaciesAsync(
            GetCurrentUserId(),
            cancellationToken)));

    [HttpPost("offers")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024 + 64 * 1024)]
    public async Task<IActionResult> CreateDonationOffer([FromForm] CreateMedicineDonationOfferFormRequest form, CancellationToken cancellationToken)
    {
        if (form.Image is null || form.Image.Length == 0)
            return BadRequest(new { error = "A medicine image is required." });

        if (form.Image.Length > 5 * 1024 * 1024 ||
            form.Image.ContentType is not ("image/jpeg" or "image/png" or "image/webp"))
            return BadRequest(new { error = "Only JPG, PNG, and WebP images up to 5 MB are allowed." });

        await using var stream = new MemoryStream();
        await form.Image.CopyToAsync(stream, cancellationToken);
        var imageData = stream.ToArray();
        if (!HasValidImageSignature(imageData, form.Image.ContentType))
            return BadRequest(new { error = "The uploaded file content is not a valid image." });

        var request = new CreateMedicineDonationOfferRequest
        {
            MedicineId = form.MedicineId,
            ReviewingPharmacyId = form.ReviewingPharmacyId,
            TargetOrganizationId = form.TargetOrganizationId,
            CampaignId = form.CampaignId,
            PackageCount = form.PackageCount,
            ExpiryDateUtc = form.ExpiryDateUtc,
            IsSealed = form.IsSealed,
            Notes = form.Notes,
            ImageData = imageData,
            ImageContentType = form.Image.ContentType,
            ImageFileName = NormalizeImageFileName(form.Image.FileName)
        };

        var validationResult = await donationOfferValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            foreach (var error in validationResult.Errors)
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);

            return ValidationProblem(ModelState);
        }

        return await ExecuteAsync(async () => Ok(await donationNetworkService.CreateDonationOfferAsync(GetCurrentUserId(), request, cancellationToken)));
    }

    private static string NormalizeImageFileName(string fileName)
    {
        var normalized = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(normalized)) return "donation-image";
        return normalized.Length <= 255 ? normalized : normalized[..255];
    }

    private static bool HasValidImageSignature(byte[] data, string contentType) => contentType switch
    {
        "image/jpeg" => data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF,
        "image/png" => data.Length >= 8 && data.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
        "image/webp" => data.Length >= 12 && data.AsSpan(0, 4).SequenceEqual("RIFF"u8) && data.AsSpan(8, 4).SequenceEqual("WEBP"u8),
        _ => false
    };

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
            // The request already passed JWT authentication. Reaching this
            // branch means the authenticated account is not allowed to use
            // the operation (for example, it was deactivated), so returning
            // 401 would incorrectly make the client discard a valid session.
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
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
