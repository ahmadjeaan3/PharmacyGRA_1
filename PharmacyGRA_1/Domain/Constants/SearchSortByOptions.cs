namespace PharmacyProjectGRA.Domain.Constants;

public static class SearchSortByOptions
{
    public const string BestMatch = "BestMatch";
    public const string Distance = "Distance";
    public const string OpenNow = "OpenNow";
    public const string Rating = "Rating";
    public const string PriceLowToHigh = "PriceLowToHigh";

    public static readonly IReadOnlyCollection<string> All =
    [
        BestMatch,
        Distance,
        OpenNow,
        Rating,
        PriceLowToHigh
    ];
}
