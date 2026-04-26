namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserDashboardDto
{
    public UserProfileDto Profile { get; set; } = new();
    public UserLocationContextDto? LocationContext { get; set; }
    public int ActiveRequestsCount { get; set; }
    public int PendingRequestsCount { get; set; }
    public int CompletedRequestsCount { get; set; }
    public int RecentSearchesCount { get; set; }
    public int OpenNearbyPharmaciesCount { get; set; }
    public IReadOnlyList<UserMedicineRequestSummaryDto> RecentRequests { get; set; } = [];
    public IReadOnlyList<UserSearchHistoryDto> RecentSearches { get; set; } = [];
}
