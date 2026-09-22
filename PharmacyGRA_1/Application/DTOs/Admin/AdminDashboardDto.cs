namespace PharmacyProjectGRA.Application.DTOs.Admin;

public class AdminDashboardDto
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int TotalPharmacies { get; set; }
    public int ApprovedPharmacies { get; set; }
    public int PendingPharmacies { get; set; }
    public int TotalOrganizations { get; set; }
    public int ApprovedOrganizations { get; set; }
    public int PendingOrganizations { get; set; }
    public int TotalWarehouses { get; set; }
    public int ApprovedWarehouses { get; set; }
    public int PendingWarehouses { get; set; }
    public int PendingOrganizationVerifications { get; set; }
    public int TotalMedicineRequests { get; set; }
    public int ActiveMedicineRequests { get; set; }
    public int PendingMedicineRequests { get; set; }
    public int AvailableMedicineRequests { get; set; }
    public int UnavailableMedicineRequests { get; set; }
    public int CancelledMedicineRequests { get; set; }
    public int TotalDonationOffers { get; set; }
    public int PendingDonationOffers { get; set; }
    public int TotalAssistanceRequests { get; set; }
    public int OpenAssistanceRequests { get; set; }
    public int TotalSearches { get; set; }
    public int SearchesLast7Days { get; set; }
    public int PeriodDays { get; set; }
    public DateTime? PeriodStartUtc { get; set; }
    public int NewUsersInPeriod { get; set; }
    public int NewPharmaciesInPeriod { get; set; }
    public int NewOrganizationsInPeriod { get; set; }
    public int NewWarehousesInPeriod { get; set; }
    public DateTime GeneratedAtUtc { get; set; }
    public IReadOnlyList<AdminDashboardRequestStatusCountDto> RequestStatusCounts { get; set; } = [];
    public IReadOnlyList<AdminDashboardRecentMedicineRequestDto> RecentMedicineRequests { get; set; } = [];
    public IReadOnlyList<AdminDashboardTopSearchDto> TopSearchQueries { get; set; } = [];
    public int DemographicUsersTotal { get; set; }
    public int UsersWithKnownAge { get; set; }
    public int UsersWithKnownLocation { get; set; }
    public IReadOnlyList<AdminDashboardDistributionItemDto> AgeGroups { get; set; } = [];
    public IReadOnlyList<AdminDashboardDistributionItemDto> GeographicDistribution { get; set; } = [];
}

public class AdminDashboardDistributionItemDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}
