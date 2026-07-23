using PharmacyProjectGRA.Application.Abstractions.Search;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class RankingService : IRankingService
{
    public IReadOnlyList<UserPharmacySummaryDto> RankPharmacies(
        IEnumerable<UserPharmacySummaryDto> pharmacies,
        string sortBy,
        int take,
        int radiusInMeters)
    {
        var normalizedTake = take < 1 ? 20 : Math.Min(take, 100);

        return pharmacies
            .Select(pharmacy =>
            {
                pharmacy.RankingScore = ComputePharmacyScore(pharmacy, sortBy, radiusInMeters);
                return pharmacy;
            })
            .OrderByDescending(x => x.RankingScore)
            .ThenBy(x => x.DistanceMeters)
            .ThenByDescending(x => x.IsOpenNow)
            .ThenByDescending(x => x.AverageRating)
            .ThenBy(x => x.PharmacyName)
            .Take(normalizedTake)
            .ToList();
    }

    public IReadOnlyList<NearbyMedicineResultDto> RankMedicineResults(
        IEnumerable<NearbyMedicineResultDto> results,
        string sortBy,
        int take,
        int radiusInMeters)
    {
        var normalizedTake = take < 1 ? 20 : Math.Min(take, 100);

        return results
            .Select(result =>
            {
                result.RankingScore = ComputeMedicineScore(result, sortBy, radiusInMeters);
                result.Pharmacy.RankingScore = ComputePharmacyScore(result.Pharmacy, sortBy, radiusInMeters);
                return result;
            })
            .OrderByDescending(x => x.RankingScore)
            .ThenBy(x => x.Pharmacy.DistanceMeters)
            .ThenByDescending(x => x.Pharmacy.IsOpenNow)
            .ThenBy(x => x.SellingPrice.HasValue ? 0 : 1)
            .ThenBy(x => x.SellingPrice)
            .ThenBy(x => x.MedicineName)
            .Take(normalizedTake)
            .ToList();
    }

    public double ComputePharmacyScore(UserPharmacySummaryDto pharmacy, string sortBy, int radiusInMeters)
    {
        var normalizedSortBy = NormalizeSortBy(sortBy, SearchSortByOptions.Distance);
        var distanceScore = NormalizeDistance(pharmacy.DistanceMeters, radiusInMeters);
        var openScore = pharmacy.IsOpenNow ? 1d : 0d;
        var ratingScore = NormalizeRating(pharmacy.AverageRating);
        var verifiedScore = pharmacy.IsLocationVerified ? 1d : 0d;
        var deliveryScore = pharmacy.HasDeliveryService ? 1d : 0d;

        var score = normalizedSortBy switch
        {
            SearchSortByOptions.Distance => distanceScore * 0.85 + openScore * 0.10 + ratingScore * 0.05,
            SearchSortByOptions.OpenNow => openScore * 0.70 + distanceScore * 0.20 + ratingScore * 0.10,
            SearchSortByOptions.Rating => ratingScore * 0.70 + openScore * 0.15 + distanceScore * 0.15,
            SearchSortByOptions.PriceLowToHigh => distanceScore * 0.70 + openScore * 0.20 + ratingScore * 0.10,
            _ => distanceScore * 0.45 + openScore * 0.20 + ratingScore * 0.20 + verifiedScore * 0.10 + deliveryScore * 0.05
        };

        return Math.Round(score * 100, 2);
    }

    public double ComputeMedicineScore(NearbyMedicineResultDto result, string sortBy, int radiusInMeters)
    {
        var normalizedSortBy = NormalizeSortBy(sortBy, SearchSortByOptions.BestMatch);
        var distanceScore = NormalizeDistance(result.Pharmacy.DistanceMeters, radiusInMeters);
        var openScore = result.Pharmacy.IsOpenNow ? 1d : 0d;
        var ratingScore = NormalizeRating(result.Pharmacy.AverageRating);
        var verifiedScore = result.Pharmacy.IsLocationVerified ? 1d : 0d;
        var deliveryScore = result.Pharmacy.HasDeliveryService ? 1d : 0d;
        var priceScore = result.SellingPrice.HasValue ? NormalizePrice(result.SellingPrice.Value) : 0d;

        var score = normalizedSortBy switch
        {
            SearchSortByOptions.Distance => distanceScore * 0.75 + openScore * 0.15 + ratingScore * 0.10,
            SearchSortByOptions.OpenNow => openScore * 0.55 + distanceScore * 0.20 + ratingScore * 0.15 + priceScore * 0.10,
            SearchSortByOptions.Rating => ratingScore * 0.55 + distanceScore * 0.20 + openScore * 0.15 + priceScore * 0.10,
            SearchSortByOptions.PriceLowToHigh => priceScore * 0.60 + distanceScore * 0.20 + openScore * 0.10 + ratingScore * 0.10,
            _ => distanceScore * 0.35 + openScore * 0.20 + ratingScore * 0.15 + priceScore * 0.15 + verifiedScore * 0.10 + deliveryScore * 0.05
        };

        return Math.Round(score * 100, 2);
    }

    private static string NormalizeSortBy(string? sortBy, string fallback)
    {
        if (string.IsNullOrWhiteSpace(sortBy))
        {
            return fallback;
        }

        return SearchSortByOptions.All.FirstOrDefault(x => x.Equals(sortBy.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? fallback;
    }

    private static double NormalizeDistance(double distanceMeters, int radiusInMeters)
    {
        var normalizedRadius = radiusInMeters < 100 ? 5000d : radiusInMeters;
        var ratio = Math.Min(Math.Max(distanceMeters, 0d) / normalizedRadius, 1d);
        return 1d - ratio;
    }

    private static double NormalizeRating(double averageRating)
    {
        var normalized = Math.Clamp(averageRating, 0d, 5d);
        return normalized / 5d;
    }

    private static double NormalizePrice(decimal price)
    {
        var numericPrice = Math.Max(0.01d, decimal.ToDouble(price));
        var logarithmic = 1d / (1d + Math.Log10(numericPrice + 1d));
        return Math.Clamp(logarithmic, 0d, 1d);
    }
}
