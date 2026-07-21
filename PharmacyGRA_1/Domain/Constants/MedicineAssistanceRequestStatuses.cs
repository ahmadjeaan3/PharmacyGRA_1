namespace PharmacyProjectGRA.Domain.Constants;

public static class MedicineAssistanceRequestStatuses
{
    public const string Open = "Open";
    public const string UnderReview = "UnderReview";
    public const string Fulfilled = "Fulfilled";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";
    public static readonly IReadOnlyCollection<string> All =
    [
        Open,
        UnderReview,
        Fulfilled,
        Rejected,
        Cancelled
    ];
}
