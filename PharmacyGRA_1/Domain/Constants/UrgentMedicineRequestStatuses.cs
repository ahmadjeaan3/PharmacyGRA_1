namespace PharmacyProjectGRA.Domain.Constants;

public static class UrgentMedicineRequestStatuses
{
    public const string New = "New";
    public const string InProgress = "InProgress";
    public const string Resolved = "Resolved";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyCollection<string> All =
    [
        New,
        InProgress,
        Resolved,
        Cancelled
    ];
}
