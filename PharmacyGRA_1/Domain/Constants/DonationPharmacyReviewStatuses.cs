namespace PharmacyProjectGRA.Domain.Constants;

public static class DonationPharmacyReviewStatuses
{
    public const string Pending = "PendingPharmacyReview";
    public const string Approved = "PharmacyApproved";
    public const string Rejected = "PharmacyRejected";
    public const string Received = "ReceivedByPharmacy";

    public static readonly IReadOnlyCollection<string> All =
    [
        Pending,
        Approved,
        Rejected,
        Received
    ];
}
