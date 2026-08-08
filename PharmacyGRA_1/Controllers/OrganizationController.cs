using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Api.Contracts.Organizations;
using PharmacyProjectGRA.Application.Abstractions.Organizations;
using PharmacyProjectGRA.Application.DTOs.Organizations;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/organization")]
[Authorize(Roles = "Organization")]
public class OrganizationController(
    IOrganizationManagementService organizationManagementService)
    : ControllerBase
{
    [HttpGet("me")]
    public async Task<IActionResult> GetMyOrganization(
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .GetMyOrganizationAsync(
                        GetCurrentUserId(),
                        cancellationToken)));

    [HttpGet("me/dashboard")]
    public async Task<IActionResult> GetMyDashboard(
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .GetMyOrganizationAsync(
                        GetCurrentUserId(),
                        cancellationToken)));

    [HttpPut("me/profile")]
    public async Task<IActionResult> UpdateMyProfile(
        [FromBody] UpdateOrganizationProfileRequest request,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .UpdateMyProfileAsync(
                        GetCurrentUserId(),
                        request,
                        cancellationToken)));

    [HttpGet("me/verification")]
    public async Task<IActionResult> GetMyVerification(
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .GetMyVerificationAsync(
                        GetCurrentUserId(),
                        cancellationToken)));

    [HttpPost("me/verification/documents")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10_485_760)]
    public async Task<IActionResult> UploadVerificationDocument(
        [FromForm]
        UploadOrganizationVerificationDocumentRequest request,
        CancellationToken cancellationToken)
    {
        if (request.File is null)
        {
            return BadRequest(new
            {
                error =
                    "Verification document file is required.",
            });
        }

        if (request.File.Length <= 0)
        {
            return BadRequest(new
            {
                error =
                    "Verification document file is empty.",
            });
        }

        await using var stream =
            request.File.OpenReadStream();

        return await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .UploadVerificationDocumentAsync(
                        GetCurrentUserId(),
                        request.DocumentType,
                        request.File.FileName,
                        request.File.ContentType,
                        request.File.Length,
                        stream,
                        cancellationToken)));
    }

    [HttpGet(
        "me/verification/documents/{documentId:guid}")]
    public async Task<IActionResult>
        GetMyVerificationDocument(
            Guid documentId,
            CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var document =
                await organizationManagementService
                    .GetMyVerificationDocumentAsync(
                        GetCurrentUserId(),
                        documentId,
                        cancellationToken);

            return PhysicalFile(
                document.AbsolutePath,
                document.ContentType,
                document.OriginalFileName);
        });

    /*
     * =========================
     * الحملات
     * =========================
     */

    [HttpGet("me/campaigns")]
    public async Task<IActionResult> GetMyCampaigns(
        [FromQuery] string? status,
        [FromQuery] int take = 20,
        CancellationToken cancellationToken = default) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .GetMyCampaignsAsync(
                        GetCurrentUserId(),
                        status,
                        take,
                        cancellationToken)));

    [HttpPost("me/campaigns")]
    public async Task<IActionResult> CreateCampaign(
        [FromBody]
        CreateDonationCampaignRequest request,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .CreateCampaignAsync(
                        GetCurrentUserId(),
                        request,
                        cancellationToken)));

    [HttpPut("me/campaigns/{campaignId:guid}")]
    public async Task<IActionResult> UpdateCampaign(
        Guid campaignId,
        [FromBody]
        UpdateDonationCampaignRequest request,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .UpdateCampaignAsync(
                        GetCurrentUserId(),
                        campaignId,
                        request,
                        cancellationToken)));

    [HttpDelete("me/campaigns/{campaignId:guid}")]
    public async Task<IActionResult> DeleteCampaign(
        Guid campaignId,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            await organizationManagementService
                .DeleteCampaignAsync(
                    GetCurrentUserId(),
                    campaignId,
                    cancellationToken);

            return NoContent();
        });

    [HttpPut(
        "me/campaigns/{campaignId:guid}/status")]
    public async Task<IActionResult>
        UpdateCampaignStatus(
            Guid campaignId,
            [FromBody]
            UpdateDonationCampaignStatusRequest request,
            CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .UpdateCampaignStatusAsync(
                        GetCurrentUserId(),
                        campaignId,
                        request,
                        cancellationToken)));

    /*
     * =========================
     * عروض التبرع
     * =========================
     */

    [HttpGet("me/donation-offers")]
    public async Task<IActionResult>
        GetMyDonationOffers(
            [FromQuery]
            OrganizationDonationOfferQueryRequest request,
            CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .GetMyDonationOffersAsync(
                        GetCurrentUserId(),
                        request,
                        cancellationToken)));

    [HttpPut(
        "me/donation-offers/{offerId:guid}/review")]
    public async Task<IActionResult>
        ReviewDonationOffer(
            Guid offerId,
            [FromBody]
            ReviewDonationOfferRequest request,
            CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .ReviewDonationOfferAsync(
                        GetCurrentUserId(),
                        offerId,
                        request,
                        cancellationToken)));

    /*
     * =========================
     * طلبات المساعدة
     * =========================
     */

    [HttpGet("me/assistance-requests")]
    public async Task<IActionResult>
        GetMyAssistanceRequests(
            [FromQuery]
            OrganizationAssistanceRequestQueryRequest
                request,
            CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .GetMyAssistanceRequestsAsync(
                        GetCurrentUserId(),
                        request,
                        cancellationToken)));

    [HttpPut(
        "me/assistance-requests/{requestId:guid}/status")]
    public async Task<IActionResult>
        UpdateAssistanceRequestStatus(
            Guid requestId,
            [FromBody]
            UpdateAssistanceRequestStatusRequest request,
            CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
            Ok(
                await organizationManagementService
                    .UpdateAssistanceRequestStatusAsync(
                        GetCurrentUserId(),
                        requestId,
                        request,
                        cancellationToken)));

    private async Task<IActionResult> ExecuteAsync(
        Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new
            {
                error = ex.Message,
            });
        }
        catch (FileNotFoundException ex)
        {
            return NotFound(new
            {
                error = ex.Message,
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                error = ex.Message,
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new
            {
                error = ex.Message,
            });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userId =
            User.FindFirstValue(
                ClaimTypes.NameIdentifier);

        return Guid.TryParse(
            userId,
            out var parsedUserId)
            ? parsedUserId
            : throw new UnauthorizedAccessException(
                "Authenticated user identifier is missing.");
    }
}