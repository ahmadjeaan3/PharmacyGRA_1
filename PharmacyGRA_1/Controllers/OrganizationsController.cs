using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Organizations;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/organizations")]
public class OrganizationsController(IOrganizationManagementService organizationManagementService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetOrganizations(CancellationToken cancellationToken) =>
        Ok(await organizationManagementService.GetApprovedOrganizationsAsync(cancellationToken));

    [HttpGet("campaigns/active")]
    public async Task<IActionResult> GetActiveCampaigns([FromQuery] Guid? organizationId, [FromQuery] int take = 20, CancellationToken cancellationToken = default) =>
        Ok(await organizationManagementService.GetActiveCampaignsAsync(organizationId, take, cancellationToken));

    [HttpGet("{organizationId:guid}")]
    public async Task<IActionResult> GetOrganization(Guid organizationId, CancellationToken cancellationToken)
    {
        var organization = await organizationManagementService.GetOrganizationDetailsAsync(organizationId, cancellationToken);
        return organization is null ? NotFound() : Ok(organization);
    }
}
