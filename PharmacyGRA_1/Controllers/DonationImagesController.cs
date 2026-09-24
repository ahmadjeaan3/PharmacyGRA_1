using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/donation-images")]
[Authorize(Roles = "User,Pharmacy,Organization,Admin")]
public sealed class DonationImagesController(PharmacyDbContext context) : ControllerBase
{
    [HttpGet("{offerId:guid}")]
    public async Task<IActionResult> GetImage(Guid offerId, CancellationToken cancellationToken)
    {
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawUserId, out var userId)) return Forbid();

        var isAdmin = User.IsInRole("Admin");
        var image = await context.MedicineDonationOfferImages
            .AsNoTracking()
            .Where(image => image.MedicineDonationOfferId == offerId &&
                (isAdmin || image.MedicineDonationOffer.DonorUserId == userId ||
                 (image.MedicineDonationOffer.ReviewingPharmacyProfile != null && image.MedicineDonationOffer.ReviewingPharmacyProfile.AppUserId == userId) ||
                 (image.MedicineDonationOffer.TargetOrganizationProfile != null && image.MedicineDonationOffer.TargetOrganizationProfile.AppUserId == userId) ||
                 (image.MedicineDonationOffer.DonationCampaign != null && image.MedicineDonationOffer.DonationCampaign.OrganizationProfile.AppUserId == userId)))
            .Select(image => new { image.Data, image.ContentType, image.FileName })
            .FirstOrDefaultAsync(cancellationToken);

        if (image is null || image.Data.Length == 0) return NotFound();
        Response.Headers.CacheControl = "private,max-age=300";
        return File(image.Data, image.ContentType, image.FileName);
    }

    [HttpDelete("{offerId:guid}")]
    public async Task<IActionResult> DeleteImage(Guid offerId, CancellationToken cancellationToken)
    {
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawUserId, out var userId)) return Forbid();

        var isAdmin = User.IsInRole("Admin");
        var image = await context.MedicineDonationOfferImages
            .Where(image => image.MedicineDonationOfferId == offerId &&
                (isAdmin || image.MedicineDonationOffer.DonorUserId == userId ||
                 (image.MedicineDonationOffer.TargetOrganizationProfile != null &&
                  image.MedicineDonationOffer.TargetOrganizationProfile.AppUserId == userId)))
            .FirstOrDefaultAsync(cancellationToken);

        if (image is null) return NotFound();

        context.MedicineDonationOfferImages.Remove(image);
        await context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
