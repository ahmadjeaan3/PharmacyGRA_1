using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Admin;
using PharmacyProjectGRA.Application.DTOs.Admin;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class AdminDashboardService(PharmacyDbContext context) : IAdminDashboardService
{
    public async Task<AdminDashboardDto> GetDashboardAsync(int days = 7, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var sevenDaysAgo = now.AddDays(-7);
        var normalizedDays = days is 1 or 7 or 30 or 90 ? days : 0;
        DateTime? periodStart = normalizedDays == 0 ? null : now.AddDays(-normalizedDays);

        var totalUsers = await context.Users.CountAsync(cancellationToken);
        var activeUsers = await context.Users.CountAsync(x => x.IsActive, cancellationToken);
        var totalPharmacies = await context.PharmacyProfiles.CountAsync(cancellationToken);
        var approvedPharmacies = await context.PharmacyProfiles.CountAsync(x => x.IsApproved, cancellationToken);
        var totalOrganizations = await context.OrganizationProfiles.CountAsync(cancellationToken);
        var approvedOrganizations = await context.OrganizationProfiles.CountAsync(x => x.IsApproved, cancellationToken);
        var totalWarehouses = await context.WarehouseProfiles.CountAsync(cancellationToken);
        var approvedWarehouses = await context.WarehouseProfiles.CountAsync(x => x.IsApproved, cancellationToken);
        var pendingOrganizationVerifications = await context.OrganizationProfiles.CountAsync(
            x => x.VerificationStatus == OrganizationVerificationStatuses.PendingDocuments ||
                 x.VerificationStatus == OrganizationVerificationStatuses.PendingReview ||
                 x.VerificationStatus == OrganizationVerificationStatuses.NeedsUpdate,
            cancellationToken);

        var allMedicineRequests = await context.MedicineRequests
            .AsNoTracking()
            .Include(x => x.Medicine)
            .Include(x => x.User)
            .Include(x => x.PharmacyProfile)
            .Where(x => !periodStart.HasValue || x.CreatedAtUtc >= periodStart.Value)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var requestStatusCounts = allMedicineRequests
            .GroupBy(x => MedicineRequestWorkflow.Normalize(x.Status))
            .Select(x => new AdminDashboardRequestStatusCountDto
            {
                Status = x.Key,
                StatusDisplayText = MedicineRequestWorkflow.GetDisplayText(x.Key),
                Count = x.Count()
            })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Status)
            .ToList();

        var recentMedicineRequests = allMedicineRequests
            .Take(10)
            .Select(x => new AdminDashboardRecentMedicineRequestDto
            {
                RequestId = x.Id,
                RequestCode = x.RequestCode,
                Status = x.Status,
                StatusDisplayText = MedicineRequestWorkflow.GetDisplayText(x.Status),
                MedicineName = x.Medicine.Name,
                PharmacyName = x.PharmacyProfile.PharmacyName,
                UserFullName = x.User.FullName,
                CreatedAtUtc = x.CreatedAtUtc,
                StatusUpdatedAtUtc = x.StatusUpdatedAtUtc
            })
            .ToList();

        var topSearchQueries = await context.SearchHistories
            .AsNoTracking()
            .Where(x =>
                !string.IsNullOrWhiteSpace(x.Query) &&
                (!periodStart.HasValue || x.SearchedAtUtc >= periodStart.Value))
            .GroupBy(x => x.Query)
            .Select(x => new AdminDashboardTopSearchDto
            {
                Query = x.Key,
                Count = x.Count()
            })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Query)
            .Take(5)
            .ToListAsync(cancellationToken);

        return new AdminDashboardDto
        {
            TotalUsers = totalUsers,
            ActiveUsers = activeUsers,
            TotalPharmacies = totalPharmacies,
            ApprovedPharmacies = approvedPharmacies,
            PendingPharmacies = totalPharmacies - approvedPharmacies,
            TotalOrganizations = totalOrganizations,
            ApprovedOrganizations = approvedOrganizations,
            PendingOrganizations = totalOrganizations - approvedOrganizations,
            TotalWarehouses = totalWarehouses,
            ApprovedWarehouses = approvedWarehouses,
            PendingWarehouses = totalWarehouses - approvedWarehouses,
            PendingOrganizationVerifications = pendingOrganizationVerifications,
            TotalMedicineRequests = allMedicineRequests.Count,
            ActiveMedicineRequests = allMedicineRequests.Count(x => MedicineRequestWorkflow.IsActiveStatus(x.Status)),
            PendingMedicineRequests = allMedicineRequests.Count(x => MedicineRequestWorkflow.Normalize(x.Status) == MedicineRequestStatuses.Pending),
            AvailableMedicineRequests = allMedicineRequests.Count(x => MedicineRequestWorkflow.Normalize(x.Status) == MedicineRequestStatuses.Available),
            UnavailableMedicineRequests = allMedicineRequests.Count(x => MedicineRequestWorkflow.Normalize(x.Status) == MedicineRequestStatuses.Unavailable),
            CancelledMedicineRequests = allMedicineRequests.Count(x => MedicineRequestWorkflow.Normalize(x.Status) == MedicineRequestStatuses.Cancelled),
            TotalDonationOffers = await context.MedicineDonationOffers.CountAsync(x => !periodStart.HasValue || x.CreatedAtUtc >= periodStart.Value, cancellationToken),
            PendingDonationOffers = await context.MedicineDonationOffers.CountAsync(x => (!periodStart.HasValue || x.CreatedAtUtc >= periodStart.Value) && x.Status == DonationOfferStatuses.PendingReview, cancellationToken),
            TotalAssistanceRequests = await context.MedicineAssistanceRequests.CountAsync(x => !periodStart.HasValue || x.CreatedAtUtc >= periodStart.Value, cancellationToken),
            OpenAssistanceRequests = await context.MedicineAssistanceRequests.CountAsync(x => (!periodStart.HasValue || x.CreatedAtUtc >= periodStart.Value) && (x.Status == MedicineAssistanceRequestStatuses.Open || x.Status == MedicineAssistanceRequestStatuses.UnderReview), cancellationToken),
            TotalSearches = await context.SearchHistories.CountAsync(x => !periodStart.HasValue || x.SearchedAtUtc >= periodStart.Value, cancellationToken),
            SearchesLast7Days = await context.SearchHistories.CountAsync(x => x.SearchedAtUtc >= sevenDaysAgo, cancellationToken),
            PeriodDays = normalizedDays,
            PeriodStartUtc = periodStart,
            NewUsersInPeriod = await context.Users.CountAsync(x => !periodStart.HasValue || x.CreatedAtUtc >= periodStart.Value, cancellationToken),
            NewPharmaciesInPeriod = await context.PharmacyProfiles.CountAsync(x => !periodStart.HasValue || x.CreatedAtUtc >= periodStart.Value, cancellationToken),
            NewOrganizationsInPeriod = await context.OrganizationProfiles.CountAsync(x => !periodStart.HasValue || x.CreatedAtUtc >= periodStart.Value, cancellationToken),
            NewWarehousesInPeriod = await context.WarehouseProfiles.CountAsync(x => !periodStart.HasValue || x.CreatedAtUtc >= periodStart.Value, cancellationToken),
            GeneratedAtUtc = now,
            RequestStatusCounts = requestStatusCounts,
            RecentMedicineRequests = recentMedicineRequests,
            TopSearchQueries = topSearchQueries
        };
    }
}

