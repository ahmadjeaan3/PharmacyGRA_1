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
    public async Task<IActionResult> GetPendingPharmacies(CancellationToken cancellationToken)
    {
        var pharmacies = await adminManagementService.GetPendingPharmaciesAsync(cancellationToken);
        return Ok(pharmacies);
    }

    [HttpPut("pharmacies/{pharmacyId:guid}/approval")]
    [ProducesResponseType(typeof(AdminPharmacyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePharmacyApproval(
        Guid pharmacyId,
        [FromBody] UpdatePharmacyApprovalRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var pharmacy = await adminManagementService.UpdatePharmacyApprovalAsync(pharmacyId, request, cancellationToken);
            return Ok(pharmacy);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
