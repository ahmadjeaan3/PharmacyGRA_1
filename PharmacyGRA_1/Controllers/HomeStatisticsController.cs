using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.DTOs.Public;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/home-statistics")]
public class HomeStatisticsController(PharmacyDbContext context) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<HomeStatisticsDto> Get(CancellationToken cancellationToken) =>
        await BuildStatistics(cancellationToken);

    [AllowAnonymous]
    [HttpPost("visit")]
    public async Task<ActionResult<HomeStatisticsDto>> TrackVisit(
        TrackHomeVisitRequest request,
        CancellationToken cancellationToken)
    {
        var visitorId = request.VisitorId?.Trim();
        if (string.IsNullOrWhiteSpace(visitorId) || visitorId.Length > 100)
            return BadRequest("A valid visitor identifier is required.");

        var visitorHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(visitorId)));
        var now = DateTime.UtcNow;
        var updated = await context.HomePageVisitors
            .Where(x => x.VisitorHash == visitorHash)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.LastVisitedAtUtc, now)
                    .SetProperty(x => x.VisitCount, x => x.VisitCount + 1),
                cancellationToken);

        if (updated == 0)
        {
            context.HomePageVisitors.Add(new HomePageVisitor
            {
                VisitorHash = visitorHash,
                LastVisitedAtUtc = now
            });

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                context.ChangeTracker.Clear();
                await context.HomePageVisitors
                    .Where(x => x.VisitorHash == visitorHash)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(x => x.LastVisitedAtUtc, now)
                            .SetProperty(x => x.VisitCount, x => x.VisitCount + 1),
                        cancellationToken);
            }
        }

        return Ok(await BuildStatistics(cancellationToken));
    }

    private async Task<HomeStatisticsDto> BuildStatistics(CancellationToken cancellationToken)
    {
        var todayUtc = DateTime.UtcNow.Date;
        var uniqueVisitors = await context.HomePageVisitors.LongCountAsync(cancellationToken);
        var totalVisits = await context.HomePageVisitors
            .SumAsync(x => (long?)x.VisitCount, cancellationToken) ?? 0;

        return new HomeStatisticsDto
        {
            UniqueVisitors = uniqueVisitors,
            TotalVisits = totalVisits,
            ActiveUsers = await context.Users.CountAsync(x => x.IsActive, cancellationToken),
            ApprovedPharmacies = await context.PharmacyProfiles
                .CountAsync(x => x.IsApproved && x.AppUser.IsActive, cancellationToken),
            Medicines = await context.Medicines.CountAsync(cancellationToken),
            ApprovedOrganizations = await context.OrganizationProfiles
                .CountAsync(x => x.IsApproved && x.AppUser.IsActive, cancellationToken),
            AvailableMedicines = await context.InventoryItems
                .Where(x => x.IsAvailable && x.Quantity > 0 &&
                            (!x.ExpiryDateUtc.HasValue || x.ExpiryDateUtc.Value >= todayUtc) &&
                            x.PharmacyProfile.IsApproved && x.PharmacyProfile.AppUser.IsActive)
                .Select(x => x.MedicineId)
                .Distinct()
                .CountAsync(cancellationToken),
            CoveredCities = await context.PharmacyProfiles
                .Where(x => x.IsApproved && x.AppUser.IsActive && x.City != "")
                .Select(x => x.City)
                .Distinct()
                .CountAsync(cancellationToken),
            ConfirmedMedicineRequests =
                await context.MedicineRequests.CountAsync(
                    x => x.Status == MedicineRequestStatuses.Available,
                    cancellationToken) +
                await context.PrescriptionOrders.CountAsync(
                    x => x.Status == PrescriptionOrderStatuses.Reserved ||
                         x.Status == PrescriptionOrderStatuses.ReadyForPickup ||
                         x.Status == PrescriptionOrderStatuses.Collected,
                    cancellationToken),
            BenefitedUsers = await context.MedicineRequests
                .Where(x => x.Status == MedicineRequestStatuses.Available)
                .Select(x => x.UserId)
                .Union(context.PrescriptionOrders
                    .Where(x => x.Status == PrescriptionOrderStatuses.Reserved ||
                                x.Status == PrescriptionOrderStatuses.ReadyForPickup ||
                                x.Status == PrescriptionOrderStatuses.Collected)
                    .Select(x => x.UserId))
                .CountAsync(cancellationToken)
        };
    }
}
