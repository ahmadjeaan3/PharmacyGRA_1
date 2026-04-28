namespace PharmacyProjectGRA.Domain.Constants;

public static class MedicineRequestWorkflow
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> AllowedTransitions =
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [MedicineRequestStatuses.Pending] =
            [
                MedicineRequestStatuses.Seen,
                MedicineRequestStatuses.Accepted,
                MedicineRequestStatuses.Rejected
            ],
            [MedicineRequestStatuses.Seen] =
            [
                MedicineRequestStatuses.Accepted,
                MedicineRequestStatuses.Rejected
            ],
            [MedicineRequestStatuses.Accepted] =
            [
                MedicineRequestStatuses.ReadyForPickup,
                MedicineRequestStatuses.Rejected
            ],
            [MedicineRequestStatuses.ReadyForPickup] =
            [
                MedicineRequestStatuses.Fulfilled
            ]
        };

    public static string Normalize(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return string.Empty;
        }

        var normalized = status.Trim();

        if (string.Equals(normalized, "Completed", StringComparison.OrdinalIgnoreCase))
        {
            return MedicineRequestStatuses.Fulfilled;
        }

        if (string.Equals(normalized, "Ready", StringComparison.OrdinalIgnoreCase))
        {
            return MedicineRequestStatuses.ReadyForPickup;
        }

        return normalized;
    }

    public static bool IsSupported(string? status)
    {
        var normalized = Normalize(status);
        return MedicineRequestStatuses.All.Any(x => string.Equals(x, normalized, StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsFinalStatus(string? status)
    {
        var normalized = Normalize(status);
        return normalized is MedicineRequestStatuses.Rejected or MedicineRequestStatuses.Fulfilled or MedicineRequestStatuses.Cancelled;
    }

    public static bool IsActiveStatus(string? status)
    {
        var normalized = Normalize(status);
        return normalized is MedicineRequestStatuses.Pending or MedicineRequestStatuses.Seen or MedicineRequestStatuses.Accepted or MedicineRequestStatuses.ReadyForPickup;
    }

    public static bool CanUserCancel(string? status)
    {
        var normalized = Normalize(status);
        return normalized is MedicineRequestStatuses.Pending or MedicineRequestStatuses.Seen or MedicineRequestStatuses.Accepted;
    }

    public static IReadOnlyList<string> GetAllowedNextStatuses(string? status)
    {
        var normalized = Normalize(status);
        return AllowedTransitions.TryGetValue(normalized, out var allowed)
            ? allowed
            : [];
    }

    public static bool CanTransition(string? currentStatus, string? nextStatus)
    {
        var current = Normalize(currentStatus);
        var next = Normalize(nextStatus);

        if (string.Equals(current, next, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return GetAllowedNextStatuses(current)
            .Any(x => string.Equals(x, next, StringComparison.OrdinalIgnoreCase));
    }

    public static string GetDisplayText(string? status)
    {
        var normalized = Normalize(status);
        return normalized switch
        {
            MedicineRequestStatuses.Pending => "Pending review",
            MedicineRequestStatuses.Seen => "Seen by pharmacy",
            MedicineRequestStatuses.Accepted => "Accepted by pharmacy",
            MedicineRequestStatuses.ReadyForPickup => "Ready for pickup",
            MedicineRequestStatuses.Rejected => "Rejected",
            MedicineRequestStatuses.Fulfilled => "Completed",
            MedicineRequestStatuses.Cancelled => "Cancelled",
            _ => normalized
        };
    }
}
