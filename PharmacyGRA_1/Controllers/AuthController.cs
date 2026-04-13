using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using PharmacyProjectGRA.Application.Abstractions.Authentication;
using PharmacyProjectGRA.Application.DTOs.Auth;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("bootstrap-admin")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> BootstrapAdmin([FromBody] BootstrapAdminRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.BootstrapAdminAsync(request, cancellationToken);
        return Ok(response);
    }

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

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.LoginAsync(request, cancellationToken);
        return Ok(response);
    }
}
