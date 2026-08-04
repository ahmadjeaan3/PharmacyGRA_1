using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PharmacyProjectGRA.Application.Abstractions.Authentication;
using PharmacyProjectGRA.Application.DTOs.Auth;
namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register/user")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RegisterUser([FromBody] RegisterUserRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.RegisterUserAsync(request, cancellationToken);
        return Ok(response);
    }
    [HttpPost("register/pharmacy")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RegisterPharmacy([FromBody] RegisterPharmacyRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.RegisterPharmacyAsync(request, cancellationToken);
        return Ok(response);
    }
    [HttpPost("register/organization")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RegisterOrganization([FromBody] RegisterOrganizationRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.RegisterOrganizationAsync(request, cancellationToken);
        return Ok(response);
    }
    [HttpPost("register/warehouse")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> RegisterWarehouse([FromBody] RegisterWarehouseRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.RegisterWarehouseAsync(request, cancellationToken);
        return Ok(response);
    }
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.LoginAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("password/forgot")]
    [EnableRateLimiting("PasswordReset")]
    [ProducesResponseType(typeof(ForgotPasswordResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken) =>
        Ok(await authService.ForgotPasswordAsync(request, cancellationToken));

    [HttpPost("password/reset")]
    [EnableRateLimiting("PasswordReset")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await authService.ResetPasswordAsync(request, cancellationToken);
        return NoContent();
    }
}
