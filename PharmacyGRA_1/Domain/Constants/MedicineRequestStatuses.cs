namespace PharmacyProjectGRA.Domain.Constants;

public static class MedicineRequestStatuses
{
    public const string Pending = "Pending";
    public const string Available = "Available";
    public const string Unavailable = "Unavailable";
    public const string Cancelled = "Cancelled";
    public const string Completed = "Completed";

    public static readonly IReadOnlyCollection<string> All =
    [
        Pending,
        Available,
        Unavailable,
        Cancelled,
        Completed
    ];
}
