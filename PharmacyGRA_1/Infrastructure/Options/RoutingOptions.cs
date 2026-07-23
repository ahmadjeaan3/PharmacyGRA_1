namespace PharmacyProjectGRA.Infrastructure.Options;

public class RoutingOptions
{
    public const string SectionName = "Routing";

    public string BaseUrl { get; set; } = "https://router.project-osrm.org";
    public string Profile { get; set; } = "driving";
    public int TimeoutSeconds { get; set; } = 15;
}
