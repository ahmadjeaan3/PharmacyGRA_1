using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PharmacyProjectGRA.Application.Abstractions.Locations;
using PharmacyProjectGRA.Application.Abstractions.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Locations;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PharmaciesController(
    IPharmacyManagementService pharmacyManagementService,
    IGooglePlacesService googlePlacesService,
    IPharmacyLocationCacheService cacheService,
    ILogger<PharmaciesController> logger) : ControllerBase
{
    [HttpGet("registered/nearby")]
    public async Task<IActionResult> GetRegisteredNearby(
        [FromQuery] double lat,
        [FromQuery] double lng,
        [FromQuery] int radius = 5000,
        [FromQuery] int take = 3,
        CancellationToken cancellationToken = default)
    {
        var pharmacies = await pharmacyManagementService.GetRegisteredNearbyAsync(lat, lng, radius, take, cancellationToken);
        return Ok(new
        {
            source = "registered",
            count = pharmacies.Count,
            data = pharmacies
        });
    }

    [HttpGet("registered/{pharmacyId:guid}")]
    public async Task<IActionResult> GetRegisteredDetails(
        Guid pharmacyId,
        [FromQuery] double? lat,
        [FromQuery] double? lng,
        CancellationToken cancellationToken = default)
    {
        var pharmacy = await pharmacyManagementService.GetRegisteredDetailsAsync(pharmacyId, lat, lng, null, cancellationToken);
        return pharmacy is null ? NotFound() : Ok(pharmacy);
    }

    [HttpGet("nearby")]
    [EnableRateLimiting("GooglePlaces")]
    public async Task<IActionResult> GetNearby(
        [FromQuery] double lat,
        [FromQuery] double lng,
        [FromQuery] int radius = 2000,
        [FromQuery] bool useCache = true,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (useCache)
            {
                var cached = await cacheService.GetNearbyFromCacheAsync(lat, lng, radius, cancellationToken);
                if (cached.Count > 0)
                {
                    return Ok(new { source = "cache", count = cached.Count, data = cached });
                }
            }

            var pharmacies = await googlePlacesService.SearchNearbyAsync(lat, lng, radius, cancellationToken);

            if (pharmacies.Count > 0)
            {
                await cacheService.SaveAsync(pharmacies, cancellationToken);
            }

            return Ok(new { source = "google", count = pharmacies.Count, data = pharmacies });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get nearby pharmacies");
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "The pharmacy location provider is currently unavailable." });
        }
    }

    [HttpPost("search")]
    [EnableRateLimiting("GooglePlaces")]
    public async Task<IActionResult> Search(
        [FromBody] PharmacyLocationSearchRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var pharmacies = await googlePlacesService.SearchWithDetailsAsync(request, cancellationToken);

            if (pharmacies.Count > 0)
            {
                await cacheService.SaveAsync(pharmacies, cancellationToken);
            }

            return Ok(new { count = pharmacies.Count, data = pharmacies });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to search pharmacies");
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "The pharmacy location provider is currently unavailable." });
        }
    }

    [HttpGet("closest")]
    public async Task<IActionResult> GetClosestRegistered(
        [FromQuery] double lat,
        [FromQuery] double lng,
        [FromQuery] int take = 3,
        CancellationToken cancellationToken = default)
    {
        var pharmacies = await pharmacyManagementService.GetRegisteredNearbyAsync(lat, lng, 50000, take, cancellationToken);
        return Ok(new
        {
            source = "registered",
            userLocation = new { lat, lng },
            count = pharmacies.Count,
            pharmacies
        });
    }

    [HttpGet("external/closest")]
    [EnableRateLimiting("GooglePlaces")]
    public async Task<IActionResult> GetClosestExternal(
        [FromQuery] double lat,
        [FromQuery] double lng,
        [FromQuery] int take = 3,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var pharmacies = await googlePlacesService.SearchNearbyAsync(lat, lng, 5000, cancellationToken);

            var closest = pharmacies
                .OrderBy(x => x.Distance)
                .Take(take)
                .Select(x => new
                {
                    pharmacy = x,
                    distanceKm = Math.Round(x.Distance / 1000.0, 2)
                })
                .ToList();

            return Ok(new
            {
                userLocation = new { lat, lng },
                count = closest.Count,
                pharmacies = closest
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to get closest external pharmacies");
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "The pharmacy location provider is currently unavailable." });
        }
    }

    [HttpGet("details/{placeId}")]
    [EnableRateLimiting("GooglePlaces")]
    public async Task<IActionResult> GetDetails(string placeId, CancellationToken cancellationToken)
    {
        var details = await googlePlacesService.GetPlaceDetailsAsync(placeId, cancellationToken);
        return details is null ? NotFound() : Ok(details);
    }

    [HttpGet("photo")]
    [EnableRateLimiting("GooglePlaces")]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> GetPhoto(
        [FromQuery] string reference,
        CancellationToken cancellationToken)
    {
        var photo = await googlePlacesService.GetPhotoAsync(reference, cancellationToken);
        return photo is null ? NotFound() : File(photo.Content, photo.ContentType);
    }

    [HttpPost("cache/clear")]
    [Authorize(Roles = ApplicationRoles.Admin)]
    public async Task<IActionResult> ClearCache([FromQuery] int hours = 24, CancellationToken cancellationToken = default)
    {
        await cacheService.ClearOldCacheAsync(TimeSpan.FromHours(hours), cancellationToken);
        return Ok(new { message = $"Cache cleared for items older than {hours} hours." });
    }

    [HttpGet("health")]
    public IActionResult Health() =>
        Ok(new
        {
            status = "ok",
            timestamp = DateTime.UtcNow,
            service = "Pharmacy Locator"
        });
}
