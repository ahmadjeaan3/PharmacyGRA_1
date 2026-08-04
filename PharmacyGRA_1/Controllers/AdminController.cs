using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Admin;
using PharmacyProjectGRA.Application.Abstractions.Intelligence;
using PharmacyProjectGRA.Application.Abstractions.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Admin;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController(
    IAdminManagementService adminManagementService,
    IAdminDashboardService adminDashboardService,
    IPharmacyLicenseVerificationService licenseVerificationService,
    ILicenseAiClient licenseAiClient,
    IDrugSearchClient drugSearchClient,
    IPharmacyIntelligenceClient pharmacyIntelligenceClient) : ControllerBase
{
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(AdminDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard([FromQuery] int days = 7, CancellationToken cancellationToken = default) =>
        await ExecuteAsync(async () => Ok(await adminDashboardService.GetDashboardAsync(days, cancellationToken)));

    [HttpGet("ai-services/health")]
    public async Task<IActionResult> GetAiServicesHealth(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var licenseTask = licenseAiClient.GetHealthAsync(cancellationToken);
            var drugTask = drugSearchClient.GetHealthAsync(cancellationToken);
            var smartBotTask = pharmacyIntelligenceClient.GetHealthAsync(cancellationToken);
            await Task.WhenAll(licenseTask, drugTask, smartBotTask);
            var license = await licenseTask;
            var drug = await drugTask;
            var smartBot = await smartBotTask;

            return Ok(new
            {
                licenseVerification = new
                {
                    available = license is not null,
                    status = license?.Status ?? "disabled_or_unavailable"
                },
                drugSearch = new
                {
                    available = drug is not null,
                    status = drug?.Status ?? "disabled_or_unavailable",
                    drugsLoaded = drug?.DrugsLoaded
                },
                smartPharmacyBot = new
                {
                    available = smartBot is not null,
                    status = smartBot?.Status ?? "disabled_or_unavailable",
                    medicinesLoaded = smartBot?.MedicinesCount,
                    model = smartBot?.Model
                }
            });
        });

    [HttpGet("pharmacies/pending")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminPharmacyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingPharmacies(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await adminManagementService.GetPendingPharmaciesAsync(cancellationToken)));

    [HttpPut("pharmacies/{pharmacyId:guid}/approval")]
    [ProducesResponseType(typeof(AdminPharmacyDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdatePharmacyApproval(
        Guid pharmacyId,
        [FromBody] UpdatePharmacyApprovalRequest request,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await adminManagementService.UpdatePharmacyApprovalAsync(pharmacyId, request, cancellationToken)));

    [HttpGet("pharmacies/{pharmacyId:guid}/license-verification")]
    public async Task<IActionResult> GetPharmacyLicenseVerification(Guid pharmacyId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await licenseVerificationService.GetForAdminAsync(pharmacyId, cancellationToken)));

    [HttpGet("pharmacies/{pharmacyId:guid}/license-verification/{verificationId:guid}/document")]
    public async Task<IActionResult> GetPharmacyLicenseDocument(
        Guid pharmacyId,
        Guid verificationId,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var document = await licenseVerificationService.GetDocumentForAdminAsync(
                pharmacyId,
                verificationId,
                cancellationToken);
            return PhysicalFile(document.AbsolutePath, document.ContentType, document.OriginalFileName);
        });

    [HttpGet("organizations/pending")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminOrganizationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPendingOrganizations(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await adminManagementService.GetPendingOrganizationsAsync(cancellationToken)));

    [HttpPut("organizations/{organizationId:guid}/approval")]
    [ProducesResponseType(typeof(AdminOrganizationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateOrganizationApproval(
        Guid organizationId,
        [FromBody] UpdateOrganizationApprovalRequest request,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await adminManagementService.UpdateOrganizationApprovalAsync(organizationId, request, cancellationToken)));

    [HttpGet("warehouses/pending")]
    public async Task<IActionResult> GetPendingWarehouses(CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await adminManagementService.GetPendingWarehousesAsync(cancellationToken)));

    [HttpPut("warehouses/{warehouseId:guid}/approval")]
    public async Task<IActionResult> UpdateWarehouseApproval(
        Guid warehouseId, [FromBody] UpdateWarehouseApprovalRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await adminManagementService.UpdateWarehouseApprovalAsync(warehouseId, request, cancellationToken)));

    [HttpGet("organizations/{organizationId:guid}/verification")]
    [ProducesResponseType(typeof(AdminOrganizationVerificationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOrganizationVerification(Guid organizationId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await adminManagementService.GetOrganizationVerificationAsync(organizationId, cancellationToken)));

    [HttpPut("organizations/{organizationId:guid}/verification")]
    [ProducesResponseType(typeof(AdminOrganizationVerificationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReviewOrganizationVerification(
        Guid organizationId,
        [FromBody] ReviewOrganizationVerificationRequest request,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await adminManagementService.ReviewOrganizationVerificationAsync(organizationId, request, cancellationToken)));

    [HttpGet("organizations/{organizationId:guid}/verification/documents/{documentId:guid}")]
    public async Task<IActionResult> GetOrganizationVerificationDocument(Guid organizationId, Guid documentId, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var document = await adminManagementService.GetOrganizationVerificationDocumentAsync(organizationId, documentId, cancellationToken);
            return PhysicalFile(document.AbsolutePath, document.ContentType, document.OriginalFileName);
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
        catch (FileNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
