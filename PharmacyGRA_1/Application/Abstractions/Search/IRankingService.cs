using PharmacyProjectGRA.Application.DTOs.Users;

namespace PharmacyProjectGRA.Application.Abstractions.Search;

public interface IRankingService
{
    IReadOnlyList<UserPharmacySummaryDto> RankPharmacies(IEnumerable<UserPharmacySummaryDto> pharmacies, string sortBy, int take, int radiusInMeters);
    IReadOnlyList<NearbyMedicineResultDto> RankMedicineResults(IEnumerable<NearbyMedicineResultDto> results, string sortBy, int take, int radiusInMeters);
    double ComputePharmacyScore(UserPharmacySummaryDto pharmacy, string sortBy, int radiusInMeters);
    double ComputeMedicineScore(NearbyMedicineResultDto result, string sortBy, int radiusInMeters);
}
