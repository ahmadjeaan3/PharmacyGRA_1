namespace PharmacyProjectGRA.Domain.Constants;

public static class OrganizationVerificationStatuses
{
    public const string PendingDocuments = "PendingDocuments";
    public const string PendingReview = "PendingReview";
    public const string Approved = "Approved";
    public const string NeedsUpdate = "NeedsUpdate";
    public const string Rejected = "Rejected";

    public static readonly IReadOnlyCollection<string> All =
    [
        PendingDocuments,
        PendingReview,
        Approved,
        NeedsUpdate,
        Rejected
    ];
}
