namespace PharmacyProjectGRA.Domain.Constants;

public static class PharmacyLicenseVerificationStatuses
{
    public const string Pending = "Pending";
    public const string Processing = "Processing";
    public const string Matched = "Matched";
    public const string NeedsReview = "NeedsReview";
    public const string Failed = "Failed";

    public static readonly IReadOnlyCollection<string> All =
    [
        Pending,
        Processing,
        Matched,
        NeedsReview,
        Failed
    ];
}
