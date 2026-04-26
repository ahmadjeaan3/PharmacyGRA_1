namespace PharmacyProjectGRA.Domain.Constants;

public static class UserLocationSources
{
    public const string BrowserGps = "BrowserGps";
    public const string Manual = "Manual";
    public const string LiveRequest = "LiveRequest";
    public const string Unknown = "Unknown";

    public static readonly IReadOnlyCollection<string> All =
    [
        BrowserGps,
        Manual,
        LiveRequest,
        Unknown
    ];
}
