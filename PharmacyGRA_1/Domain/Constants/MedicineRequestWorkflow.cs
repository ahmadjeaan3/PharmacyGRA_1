namespace PharmacyProjectGRA.Domain.Constants;

public static class MedicineRequestWorkflow
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> AllowedTransitions =
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [MedicineRequestStatuses.Pending] =
            [
                MedicineRequestStatuses.Available,
                MedicineRequestStatuses.Unavailable,
                MedicineRequestStatuses.Cancelled
            ],
            [MedicineRequestStatuses.Available] = [MedicineRequestStatuses.Completed]
        };

    public static string Normalize(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return string.Empty;
        }

        var normalized = status.Trim();

        if (string.Equals(normalized, MedicineRequestStatuses.Pending, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, "Seen", StringComparison.OrdinalIgnoreCase))
        {
            return MedicineRequestStatuses.Pending;
        }

        if (string.Equals(normalized, MedicineRequestStatuses.Available, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, "InStock", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, "Accepted", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, "Ready", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, "ReadyForPickup", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, "Fulfilled", StringComparison.OrdinalIgnoreCase))
        {
            return MedicineRequestStatuses.Available;
        }

        if (string.Equals(normalized, MedicineRequestStatuses.Completed, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, "Collected", StringComparison.OrdinalIgnoreCase))
        {
            return MedicineRequestStatuses.Completed;
        }

        if (string.Equals(normalized, MedicineRequestStatuses.Unavailable, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, "NotAvailable", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, "OutOfStock", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalized, "Rejected", StringComparison.OrdinalIgnoreCase))
        {
            return MedicineRequestStatuses.Unavailable;
        }

        if (string.Equals(normalized, MedicineRequestStatuses.Cancelled, StringComparison.OrdinalIgnoreCase))
        {
            return MedicineRequestStatuses.Cancelled;
        }

        return normalized;
    }

    public static string NormalizePharmacyResponse(string? status)
    {
        var normalized = Normalize(status);
        return normalized is MedicineRequestStatuses.Available or MedicineRequestStatuses.Unavailable
            ? normalized
            : string.Empty;
    }

    public static bool IsSupported(string? status)
    {
        var normalized = Normalize(status);
        return MedicineRequestStatuses.All.Any(x => string.Equals(x, normalized, StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsPharmacyResponseSupported(string? status) =>
        !string.IsNullOrWhiteSpace(NormalizePharmacyResponse(status));

    public static bool IsFinalStatus(string? status)
    {
        var normalized = Normalize(status);
        return normalized is MedicineRequestStatuses.Completed or MedicineRequestStatuses.Unavailable or MedicineRequestStatuses.Cancelled;
    }

    public static bool IsActiveStatus(string? status)
    {
        var normalized = Normalize(status);
        return normalized is MedicineRequestStatuses.Pending or MedicineRequestStatuses.Available;
    }

    public static bool CanUserCancel(string? status)
    {
        var normalized = Normalize(status);
        return normalized == MedicineRequestStatuses.Pending;
    }

    public static bool CanPharmacyRespond(string? status)
    {
        var normalized = Normalize(status);
        return normalized == MedicineRequestStatuses.Pending;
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
            MedicineRequestStatuses.Pending => "Waiting for pharmacy response",
            MedicineRequestStatuses.Available => "Available at pharmacy",
            MedicineRequestStatuses.Unavailable => "Not available at pharmacy",
            MedicineRequestStatuses.Cancelled => "Cancelled by patient",
            MedicineRequestStatuses.Completed => "Collected from pharmacy",
            _ => normalized
        };
    }
}
