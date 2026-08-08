namespace PharmacyProjectGRA.Application.DTOs.Public;

public sealed class TrackHomeVisitRequest
{
    public string VisitorId { get; set; } = string.Empty;
}

public sealed class HomeStatisticsDto
{
    public long UniqueVisitors { get; set; }
    public long TotalVisits { get; set; }
    public int ActiveUsers { get; set; }
    public int ApprovedPharmacies { get; set; }
    public int Medicines { get; set; }
    public int ApprovedOrganizations { get; set; }
    public int AvailableMedicines { get; set; }
    public int CoveredCities { get; set; }
    public int ConfirmedMedicineRequests { get; set; }
    public int BenefitedUsers { get; set; }
}
