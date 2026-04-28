namespace PharmacyProjectGRA.Domain.Constants;

public static class MedicineRequestStatuses
{
    public const string Pending = "Pending";
    public const string Seen = "Seen";
    public const string Accepted = "Accepted";
    public const string ReadyForPickup = "ReadyForPickup";
    public const string Rejected = "Rejected";
    public const string Fulfilled = "Fulfilled";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyCollection<string> All =
    [
        Pending,
        Seen,
        Accepted,
        ReadyForPickup,
        Rejected,
        Fulfilled,
        Cancelled
    ];
}
