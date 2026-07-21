namespace PharmacyProjectGRA.Domain.Constants;

public static class DonationOfferStatuses
{
    public const string PendingReview = "PendingReview";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Received = "Received";
    public const string Cancelled = "Cancelled";
    public static readonly IReadOnlyCollection<string> All =
    [
        PendingReview,
        Approved,
        Rejected,
        Received,
        Cancelled
    ];
}
