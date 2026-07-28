namespace PharmacyProjectGRA.Infrastructure.Options;

public class SmartPharmacyBotOptions
{
    public const string SectionName = "SmartPharmacyBot";

    public bool Enabled { get; set; } = true;
    public string BaseUrl { get; set; } = "http://127.0.0.1:8000";
    public string ApiKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 90;
}
