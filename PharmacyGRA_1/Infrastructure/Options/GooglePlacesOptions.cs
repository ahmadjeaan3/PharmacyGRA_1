namespace PharmacyProjectGRA.Infrastructure.Options;

public class GooglePlacesOptions
{
    public const string SectionName = "GooglePlaces";

    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://maps.googleapis.com/maps/api/place/nearbysearch/json";
    public int DefaultRadius { get; set; } = 2000;
    public string DefaultLanguage { get; set; } = "ar";
}
