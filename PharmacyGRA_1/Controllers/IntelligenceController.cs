using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.Intelligence;
using PharmacyProjectGRA.Application.DTOs.Intelligence;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/intelligence")]
[Authorize]
public sealed class IntelligenceController(IPharmacyIntelligenceClient client) : ControllerBase
{
    [HttpGet("health")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Health(CancellationToken cancellationToken)
    {
        var result = await client.GetHealthAsync(cancellationToken);
        return result is null
            ? StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "AI service is unavailable." })
            : Ok(result);
    }

    [HttpPost("alternatives")]
    [Authorize(Roles = "User,Admin,Warehouse")]
    public async Task<IActionResult> Alternatives(
        [FromBody] AlternativeMedicineRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.MedicineName))
            return BadRequest(new { error = "Medicine name is required." });

        var normalized = request with { TopN = Math.Clamp(request.TopN, 1, 10) };
        var result = await client.GetAlternativesAsync(normalized, cancellationToken);
        return result is null
            ? StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Alternative recommendation is unavailable." })
            : Ok(result);
    }

    [HttpPost("stockout")]
    [Authorize(Roles = "Admin,Pharmacy,Warehouse")]
    public async Task<IActionResult> Stockout(
        [FromBody] StockoutPredictionRequest request,
        CancellationToken cancellationToken)
    {
        if (request.StockQuantity < 0 || request.AvgDailyConsumption < 0)
            return BadRequest(new { error = "Stock values cannot be negative." });
        if (request.Month is < 1 or > 12)
            return BadRequest(new { error = "Month must be between 1 and 12." });

        var result = await client.PredictStockoutAsync(request, cancellationToken);
        return result is null
            ? StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Stockout prediction is unavailable." })
            : Ok(result);
    }
}
