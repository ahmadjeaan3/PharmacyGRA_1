namespace PharmacyProjectGRA.Domain.Constants;

public static class DonationCampaignStatuses
{
    public const string Draft = "Draft";
    public const string Active = "Active";
    public const string Closed = "Closed";
    public const string Cancelled = "Cancelled";
    public static readonly IReadOnlyCollection<string> All =
    [
        Draft,
        Active,
        Closed,
        Cancelled
    ];
}
