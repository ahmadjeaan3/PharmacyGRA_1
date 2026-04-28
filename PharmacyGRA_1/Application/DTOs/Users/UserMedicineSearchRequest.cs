using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.DTOs.Users;

public class UserMedicineSearchRequest
{
    public string Query { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int RadiusInMeters { get; set; } = 5000;
    public int MaxResults { get; set; } = 20;
    public string SortBy { get; set; } = SearchSortByOptions.BestMatch;
}
