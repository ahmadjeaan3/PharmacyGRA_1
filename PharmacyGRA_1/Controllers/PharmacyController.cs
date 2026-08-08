using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Api.Contracts.Pharmacies;
using PharmacyProjectGRA.Application.Abstractions.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/pharmacy")]
[Authorize(Roles = "Pharmacy")]
public class PharmacyController(
    IPharmacyManagementService pharmacyManagementService,
    IPharmacyLicenseVerificationService licenseVerificationService) : ControllerBase
{
    [HttpGet("me/dashboard")]
    public async Task<IActionResult> GetMyDashboard(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.GetMyPharmacyAsync(GetCurrentUserId(), cancellationToken)));

    [HttpGet("me")]
    public async Task<IActionResult> GetMyPharmacy(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.GetMyPharmacyAsync(GetCurrentUserId(), cancellationToken)));

    [HttpPut("me/profile")]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdatePharmacyProfileRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.UpdateMyProfileAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpGet("me/license-verification")]
    public async Task<IActionResult> GetMyLicenseVerification(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await licenseVerificationService.GetMineAsync(GetCurrentUserId(), cancellationToken)));

    [HttpPost("me/license-verification")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(9_437_184)]
    public async Task<IActionResult> SubmitMyLicenseVerification(
        [FromForm] UploadPharmacyLicenseRequest request,
        CancellationToken cancellationToken)
    {
        if (request.File is null || request.File.Length <= 0)
        {
            return BadRequest(new { error = "Pharmacy license image is required." });
        }

        await using var stream = request.File.OpenReadStream();
        return await ExecuteAsync(async () => Accepted(await licenseVerificationService.SubmitAsync(
            GetCurrentUserId(),
            request.File.FileName,
            request.File.ContentType,
            request.File.Length,
            stream,
            cancellationToken)));
    }

    [HttpGet("me/license-verification/{verificationId:guid}/document")]
    public async Task<IActionResult> GetMyLicenseDocument(Guid verificationId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var document = await licenseVerificationService.GetMyDocumentAsync(
                GetCurrentUserId(),
                verificationId,
                cancellationToken);
            return PhysicalFile(document.AbsolutePath, document.ContentType, document.OriginalFileName);
        });

    [HttpPut("me/location")]
    public async Task<IActionResult> UpdateMyLocation([FromBody] UpdatePharmacyLocationRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.UpdateMyLocationAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpGet("me/location/candidates")]
    public async Task<IActionResult> GetLocationCandidates([FromQuery] PharmacyLocationCandidatesRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.GetLocationCandidatesAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpPost("me/location/link")]
    public async Task<IActionResult> LinkMyLocation([FromBody] LinkPharmacyLocationRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.LinkMyLocationAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpGet("me/open-status")]
    public async Task<IActionResult> GetMyOpenStatus(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.GetMyOpenStatusAsync(GetCurrentUserId(), cancellationToken)));

    [HttpGet("me/working-hours")]
    public async Task<IActionResult> GetMyWorkingHours(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.GetMyWorkingHoursAsync(GetCurrentUserId(), cancellationToken)));

    [HttpPut("me/working-hours")]
    public async Task<IActionResult> ReplaceMyWorkingHours([FromBody] UpdatePharmacyWorkingHoursRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.ReplaceMyWorkingHoursAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpGet("me/medicines")]
    public async Task<IActionResult> GetMyMedicines([FromQuery] PharmacyInventoryQueryRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.GetMyAvailableMedicinesAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpPost("me/medicines")]
    public async Task<IActionResult> AddMedicine([FromBody] UpsertPharmacyInventoryRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.AddMedicineAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpPost("me/medicines/manual")]
    public async Task<IActionResult> AddManualMedicine([FromBody] CreateManualPharmacyMedicineRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.AddManualMedicineAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpPost("me/medicines/batch")]
    public async Task<IActionResult> AddMedicinesBatch([FromBody] AddPharmacyInventoryBatchRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.AddMedicinesBatchAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpPut("me/medicines/{inventoryItemId:guid}")]
    public async Task<IActionResult> UpdateMedicine(Guid inventoryItemId, [FromBody] UpdatePharmacyInventoryItemRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.UpdateMedicineAsync(GetCurrentUserId(), inventoryItemId, request, cancellationToken)));

    [HttpDelete("me/medicines/{inventoryItemId:guid}")]
    public async Task<IActionResult> RemoveMedicine(Guid inventoryItemId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            await pharmacyManagementService.RemoveMedicineAsync(GetCurrentUserId(), inventoryItemId, cancellationToken);
            return NoContent();
        });

    [HttpGet("me/requests")]
    public async Task<IActionResult> GetMyRequests([FromQuery] PharmacyRequestQueryRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.GetMyRequestsAsync(GetCurrentUserId(), request, cancellationToken)));

    [HttpGet("me/requests/{requestId:guid}")]
    public async Task<IActionResult> GetMyRequest(Guid requestId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.GetMyRequestByIdAsync(GetCurrentUserId(), requestId, cancellationToken)));

    [HttpPut("me/requests/{requestId:guid}/response")]
    public async Task<IActionResult> RespondToRequest(Guid requestId, [FromBody] RespondToMedicineRequestRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.RespondToRequestAsync(GetCurrentUserId(), requestId, request, cancellationToken)));

    [HttpPost("me/requests/{requestId:guid}/confirm-pickup")]
    public async Task<IActionResult> ConfirmMedicinePickup(Guid requestId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.ConfirmMedicinePickupAsync(GetCurrentUserId(), requestId, cancellationToken)));

    [HttpGet("catalog/medicines")]
    public async Task<IActionResult> SearchCatalog([FromQuery] MedicineQueryRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await pharmacyManagementService.SearchCatalogMedicinesAsync(request, cancellationToken)));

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
        catch (FileNotFoundException ex)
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

