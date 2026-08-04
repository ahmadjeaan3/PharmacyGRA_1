namespace PharmacyProjectGRA.Infrastructure.Options;

public sealed class DrugSearchServiceOptions
{
    public const string SectionName = "DrugSearchService";

    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = "http://127.0.0.1:8002";
    public string ApiKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 5;
    public int CandidateLimit { get; set; } = 5;
    public double MinimumMatchScore { get; set; } = 85;
    public double MinimumSuggestionScore { get; set; } = 95;
}
