using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Admin;
using PharmacyProjectGRA.Application.DTOs.Admin;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController(IAdminManagementService adminManagementService) : ControllerBase
{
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
    }
}
