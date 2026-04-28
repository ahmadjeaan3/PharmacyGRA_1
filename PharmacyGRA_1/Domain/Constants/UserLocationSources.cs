using System.Text;

namespace PharmacyProjectGRA.Domain.Constants;

public static class UserLocationSources
{
    public const string BrowserGps = "BrowserGps";
    public const string Manual = "Manual";
    public const string LiveRequest = "LiveRequest";
    public const string Unknown = "Unknown";

    private static readonly IReadOnlyDictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [BrowserGps] = BrowserGps,
        ["browser"] = BrowserGps,
        ["browsergps"] = BrowserGps,
        ["gps"] = BrowserGps,
        ["geolocation"] = BrowserGps,
        [Manual] = Manual,
        ["user"] = Manual,
        [LiveRequest] = LiveRequest,
        ["live"] = LiveRequest,
        ["request"] = LiveRequest,
        [Unknown] = Unknown
    };

    public static readonly IReadOnlyCollection<string> All =
    [
        BrowserGps,
        Manual,
        LiveRequest,
        Unknown
    ];

    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = Unknown;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return Aliases.TryGetValue(Simplify(value), out normalized!);
    }

    public static string NormalizeOrDefault(string? value, string defaultValue = Unknown)
    {
        return TryNormalize(value, out var normalized)
            ? normalized
            : defaultValue;
    }

    private static string Simplify(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value.Trim())
        {
            if (!char.IsWhiteSpace(character) && character is not '-' and not '_')
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }
}
