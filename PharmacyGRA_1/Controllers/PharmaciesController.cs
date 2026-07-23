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
        if (!IsValidCoordinates(lat, lng) || radius is < 50 or > 50000 || take is < 1 or > 50)
            return BadRequest(new { error = "Coordinates, radius, or result count are outside the allowed range." });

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
        if (lat.HasValue != lng.HasValue || (lat.HasValue && !IsValidCoordinates(lat.Value, lng!.Value)))
            return BadRequest(new { error = "Latitude and longitude must be valid and provided together." });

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
        if (!IsValidCoordinates(lat, lng) || radius is < 50 or > 50000)
            return BadRequest(new { error = "Coordinates or radius are outside the allowed range." });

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
        if (!IsValidCoordinates(request.Latitude, request.Longitude) || request.Radius is < 50 or > 50000 || request.MaxResults is < 1 or > 50)
            return BadRequest(new { error = "Coordinates, radius, or result count are outside the allowed range." });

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
        if (!IsValidCoordinates(lat, lng) || take is < 1 or > 50)
            return BadRequest(new { error = "Coordinates or result count are outside the allowed range." });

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
        if (!IsValidCoordinates(lat, lng) || take is < 1 or > 20)
            return BadRequest(new { error = "Coordinates or result count are outside the allowed range." });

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
        if (string.IsNullOrWhiteSpace(placeId) || placeId.Length > 500)
            return BadRequest(new { error = "A valid place identifier is required." });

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
        if (string.IsNullOrWhiteSpace(reference) || reference.Length > 1000)
            return BadRequest(new { error = "A valid photo reference is required." });

        var photo = await googlePlacesService.GetPhotoAsync(reference, cancellationToken);
        return photo is null ? NotFound() : File(photo.Content, photo.ContentType);
    }

    [HttpPost("cache/clear")]
    [Authorize(Roles = ApplicationRoles.Admin)]
    public async Task<IActionResult> ClearCache([FromQuery] int hours = 24, CancellationToken cancellationToken = default)
    {
        if (hours is < 1 or > 8760)
            return BadRequest(new { error = "Hours must be between 1 and 8760." });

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

    private static bool IsValidCoordinates(double latitude, double longitude) =>
        double.IsFinite(latitude) && double.IsFinite(longitude) &&
        latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;
}
