using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Admin;
using PharmacyProjectGRA.Application.DTOs.Admin;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class AdminDashboardService(PharmacyDbContext context) : IAdminDashboardService
{
    public async Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var sevenDaysAgo = now.AddDays(-7);

        var totalUsers = await context.Users.CountAsync(cancellationToken);
        var activeUsers = await context.Users.CountAsync(x => x.IsActive, cancellationToken);
        var totalPharmacies = await context.PharmacyProfiles.CountAsync(cancellationToken);
        var approvedPharmacies = await context.PharmacyProfiles.CountAsync(x => x.IsApproved, cancellationToken);
        var totalOrganizations = await context.OrganizationProfiles.CountAsync(cancellationToken);
        var approvedOrganizations = await context.OrganizationProfiles.CountAsync(x => x.IsApproved, cancellationToken);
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
            .Where(x => !string.IsNullOrWhiteSpace(x.Query))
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
            PendingOrganizationVerifications = pendingOrganizationVerifications,
            TotalMedicineRequests = allMedicineRequests.Count,
            ActiveMedicineRequests = allMedicineRequests.Count(x => MedicineRequestWorkflow.IsActiveStatus(x.Status)),
            PendingMedicineRequests = allMedicineRequests.Count(x => MedicineRequestWorkflow.Normalize(x.Status) == MedicineRequestStatuses.Pending),
            ReadyForPickupRequests = allMedicineRequests.Count(x => MedicineRequestWorkflow.Normalize(x.Status) == MedicineRequestStatuses.ReadyForPickup),
            CompletedMedicineRequests = allMedicineRequests.Count(x => MedicineRequestWorkflow.Normalize(x.Status) == MedicineRequestStatuses.Fulfilled),
            RejectedMedicineRequests = allMedicineRequests.Count(x => MedicineRequestWorkflow.Normalize(x.Status) == MedicineRequestStatuses.Rejected),
            CancelledMedicineRequests = allMedicineRequests.Count(x => MedicineRequestWorkflow.Normalize(x.Status) == MedicineRequestStatuses.Cancelled),
            TotalDonationOffers = await context.MedicineDonationOffers.CountAsync(cancellationToken),
            PendingDonationOffers = await context.MedicineDonationOffers.CountAsync(x => x.Status == DonationOfferStatuses.PendingReview, cancellationToken),
            TotalAssistanceRequests = await context.MedicineAssistanceRequests.CountAsync(cancellationToken),
            OpenAssistanceRequests = await context.MedicineAssistanceRequests.CountAsync(x => x.Status == MedicineAssistanceRequestStatuses.Open || x.Status == MedicineAssistanceRequestStatuses.UnderReview, cancellationToken),
            TotalSearches = await context.SearchHistories.CountAsync(cancellationToken),
            SearchesLast7Days = await context.SearchHistories.CountAsync(x => x.SearchedAtUtc >= sevenDaysAgo, cancellationToken),
            GeneratedAtUtc = now,
            RequestStatusCounts = requestStatusCounts,
            RecentMedicineRequests = recentMedicineRequests,
            TopSearchQueries = topSearchQueries
        };
    }
}

