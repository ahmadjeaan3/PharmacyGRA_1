using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.DTOs.Admin;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
public class HomeTickerController(PharmacyDbContext context) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("api/home-ticker")]
    public async Task<IReadOnlyList<HomeTickerItemDto>> GetPublished(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return await Query()
            .Where(x => x.IsActive &&
                        (!x.StartsAtUtc.HasValue || x.StartsAtUtc <= now) &&
                        (!x.EndsAtUtc.HasValue || x.EndsAtUtc >= now))
            .OrderBy(x => x.SortOrder)
            .ThenByDescending(x => x.CreatedAtUtc)
            .Select(Map())
            .ToListAsync(cancellationToken);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("api/admin/home-ticker")]
    public async Task<IReadOnlyList<HomeTickerItemDto>> GetAll(CancellationToken cancellationToken) =>
        await Query()
            .OrderBy(x => x.SortOrder)
            .ThenByDescending(x => x.CreatedAtUtc)
            .Select(Map())
            .ToListAsync(cancellationToken);

    [Authorize(Roles = "Admin")]
    [HttpGet("api/admin/home-ticker/pharmacies")]
    public async Task<IReadOnlyList<HomeTickerPharmacyOptionDto>> GetPharmacies(CancellationToken cancellationToken) =>
        await context.PharmacyProfiles.AsNoTracking()
            .Where(x => x.IsApproved && x.AppUser.IsActive)
            .OrderBy(x => x.PharmacyName)
            .Select(x => new HomeTickerPharmacyOptionDto { Id = x.Id, Name = x.PharmacyName })
            .ToListAsync(cancellationToken);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/admin/home-ticker")]
    public async Task<ActionResult<HomeTickerItemDto>> Create(
        SaveHomeTickerItemRequest request,
        CancellationToken cancellationToken)
    {
        Validate(request);
        var item = new HomeTickerItem();
        Apply(item, request);
        context.HomeTickerItems.Add(item);
        await context.SaveChangesAsync(cancellationToken);
        return Ok(await GetById(item.Id, cancellationToken));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("api/admin/home-ticker/{id:guid}")]
    public async Task<ActionResult<HomeTickerItemDto>> Update(
        Guid id,
        SaveHomeTickerItemRequest request,
        CancellationToken cancellationToken)
    {
        Validate(request);
        var item = await context.HomeTickerItems.FindAsync([id], cancellationToken);
        if (item is null) return NotFound();
        Apply(item, request);
        await context.SaveChangesAsync(cancellationToken);
        return Ok(await GetById(id, cancellationToken));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("api/admin/home-ticker/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var item = await context.HomeTickerItems.FindAsync([id], cancellationToken);
        if (item is null) return NotFound();
        context.HomeTickerItems.Remove(item);
        await context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private IQueryable<HomeTickerItem> Query() =>
        context.HomeTickerItems.AsNoTracking().Include(x => x.PharmacyProfile);

    private async Task<HomeTickerItemDto> GetById(Guid id, CancellationToken cancellationToken) =>
        await Query().Where(x => x.Id == id).Select(Map()).SingleAsync(cancellationToken);

    private static System.Linq.Expressions.Expression<Func<HomeTickerItem, HomeTickerItemDto>> Map() =>
        x => new HomeTickerItemDto
        {
            Id = x.Id,
            Type = x.Type,
            Title = x.Title,
            Message = x.Message,
            PharmacyProfileId = x.PharmacyProfileId,
            PharmacyName = x.PharmacyProfile == null ? null : x.PharmacyProfile.PharmacyName,
            IsActive = x.IsActive,
            SortOrder = x.SortOrder,
            StartsAtUtc = x.StartsAtUtc,
            EndsAtUtc = x.EndsAtUtc
        };

    private static void Validate(SaveHomeTickerItemRequest request)
    {
        request.Type = request.Type == "DutyPharmacy" ? "DutyPharmacy" : "Announcement";
        request.Title = request.Title.Trim();
        request.Message = request.Message.Trim();
        if (request.Title.Length is < 2 or > 150) throw new InvalidOperationException("Title must be between 2 and 150 characters.");
        if (request.Message.Length is < 2 or > 500) throw new InvalidOperationException("Message must be between 2 and 500 characters.");
        if (request.Type == "DutyPharmacy" && !request.PharmacyProfileId.HasValue)
            throw new InvalidOperationException("A pharmacy is required for duty pharmacy items.");
        if (request.EndsAtUtc.HasValue && request.StartsAtUtc.HasValue && request.EndsAtUtc <= request.StartsAtUtc)
            throw new InvalidOperationException("End date must be after start date.");
    }

    private static void Apply(HomeTickerItem item, SaveHomeTickerItemRequest request)
    {
        item.Type = request.Type;
        item.Title = request.Title;
        item.Message = request.Message;
        item.PharmacyProfileId = request.Type == "DutyPharmacy" ? request.PharmacyProfileId : null;
        item.IsActive = request.IsActive;
        item.SortOrder = request.SortOrder;
        item.StartsAtUtc = request.StartsAtUtc;
        item.EndsAtUtc = request.EndsAtUtc;
    }
}
