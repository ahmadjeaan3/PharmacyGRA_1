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

        var platformUsers = await (
            from user in context.Users.AsNoTracking()
            join userRole in context.UserRoles.AsNoTracking() on user.Id equals userRole.UserId
            join role in context.Roles.AsNoTracking() on userRole.RoleId equals role.Id
            where role.Name == ApplicationRoles.User
            select new
            {
                user.Id,
                user.CurrentLatitude,
                user.CurrentLongitude,
                DateOfBirth = user.MedicalProfile != null
                    ? user.MedicalProfile.DateOfBirth
                    : null
            })
            .ToListAsync(cancellationToken);

        var today = DateOnly.FromDateTime(now);
        var validAges = platformUsers
            .Where(x => x.DateOfBirth.HasValue)
            .Select(x => CalculateAge(x.DateOfBirth!.Value, today))
            .Where(age => age is >= 0 and <= 120)
            .ToList();

        var ageGroups = new List<AdminDashboardDistributionItemDto>
        {
            Distribution("under-18", "أقل من 18 سنة", validAges.Count(age => age < 18)),
            Distribution("18-39", "شباب 18–39 سنة", validAges.Count(age => age is >= 18 and <= 39)),
            Distribution("40-59", "بالغون 40–59 سنة", validAges.Count(age => age is >= 40 and <= 59)),
            Distribution("60-plus", "كبار السن 60 سنة فأكثر", validAges.Count(age => age >= 60))
        };

        var usersWithLocation = platformUsers
            .Where(x => x.CurrentLatitude.HasValue && x.CurrentLongitude.HasValue)
            .ToList();

        var geographicDistribution = usersWithLocation
            .Select(x => FindNearestRegion(x.CurrentLatitude!.Value, x.CurrentLongitude!.Value))
            .GroupBy(x => new { x.Key, x.Label })
            .Select(group => Distribution(group.Key.Key, group.Key.Label, group.Count()))
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Label)
            .ToList();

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
            TopSearchQueries = topSearchQueries,
            DemographicUsersTotal = platformUsers.Count,
            UsersWithKnownAge = validAges.Count,
            UsersWithKnownLocation = usersWithLocation.Count,
            AgeGroups = ageGroups,
            GeographicDistribution = geographicDistribution
        };
    }

    private static AdminDashboardDistributionItemDto Distribution(
        string key,
        string label,
        int count) =>
        new()
        {
            Key = key,
            Label = label,
            Count = count
        };

    private static int CalculateAge(DateOnly dateOfBirth, DateOnly today)
    {
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    private static (string Key, string Label) FindNearestRegion(
        double latitude,
        double longitude)
    {
        var nearest = SyrianRegionCenters
            .Select(region => new
            {
                Region = region,
                Distance = DistanceKilometers(
                    latitude,
                    longitude,
                    region.Latitude,
                    region.Longitude)
            })
            .OrderBy(x => x.Distance)
            .First();

        return nearest.Distance <= 250
            ? (nearest.Region.Key, nearest.Region.Label)
            : ("outside-syria", "خارج النطاق الجغرافي السوري");
    }

    private static double DistanceKilometers(
        double latitude1,
        double longitude1,
        double latitude2,
        double longitude2)
    {
        const double earthRadiusKilometers = 6371;
        static double ToRadians(double value) => value * Math.PI / 180d;

        var latitudeDelta = ToRadians(latitude2 - latitude1);
        var longitudeDelta = ToRadians(longitude2 - longitude1);
        var originLatitude = ToRadians(latitude1);
        var destinationLatitude = ToRadians(latitude2);

        var haversine =
            Math.Pow(Math.Sin(latitudeDelta / 2), 2) +
            Math.Cos(originLatitude) *
            Math.Cos(destinationLatitude) *
            Math.Pow(Math.Sin(longitudeDelta / 2), 2);

        return earthRadiusKilometers * 2 * Math.Atan2(
            Math.Sqrt(haversine),
            Math.Sqrt(1 - haversine));
    }

    private static readonly IReadOnlyList<SyrianRegionCenter> SyrianRegionCenters =
    [
        new("damascus", "دمشق وريفها", 33.5138, 36.2765),
        new("aleppo", "حلب", 36.2021, 37.1343),
        new("homs", "حمص", 34.7324, 36.7137),
        new("hama", "حماة", 35.1318, 36.7578),
        new("latakia", "اللاذقية", 35.5317, 35.7901),
        new("tartus", "طرطوس", 34.8959, 35.8867),
        new("idlib", "إدلب", 35.9306, 36.6339),
        new("daraa", "درعا", 32.6189, 36.1021),
        new("sweida", "السويداء", 32.7090, 36.5695),
        new("deir-ez-zor", "دير الزور", 35.3359, 40.1408),
        new("raqqa", "الرقة", 35.9500, 39.0167),
        new("hasakah", "الحسكة", 36.5024, 40.7477),
        new("quneitra", "القنيطرة", 33.1259, 35.8246)
    ];

    private sealed record SyrianRegionCenter(
        string Key,
        string Label,
        double Latitude,
        double Longitude);
}

