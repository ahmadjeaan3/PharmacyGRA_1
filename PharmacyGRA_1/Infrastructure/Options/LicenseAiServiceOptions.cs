namespace PharmacyProjectGRA.Infrastructure.Options;

public sealed class LicenseAiServiceOptions
{
    public const string SectionName = "LicenseAiService";

    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = "http://127.0.0.1:8001";
    public string ApiKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 120;
    public int PollingIntervalSeconds { get; set; } = 5;
    public int MaxProcessingAttempts { get; set; } = 3;
    public int RetryDelaySeconds { get; set; } = 20;
    public int StaleProcessingMinutes { get; set; } = 5;
}
