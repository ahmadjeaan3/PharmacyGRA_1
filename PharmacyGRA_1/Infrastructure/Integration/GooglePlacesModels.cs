using System.Text.Json.Serialization;

namespace PharmacyProjectGRA.Infrastructure.Integration;

internal class GooglePlacesResponseModel
{
    [JsonPropertyName("results")]
    public List<GooglePlaceModel> Results { get; set; } = [];

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}

internal class GooglePlaceModel
{
    [JsonPropertyName("place_id")]
    public string PlaceId { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("vicinity")]
    public string? Vicinity { get; set; }

    [JsonPropertyName("geometry")]
    public GeometryModel Geometry { get; set; } = new();

    [JsonPropertyName("rating")]
    public double? Rating { get; set; }

    [JsonPropertyName("user_ratings_total")]
    public int? UserRatingsTotal { get; set; }
}

internal class GeometryModel
{
    [JsonPropertyName("location")]
    public LocationModel Location { get; set; } = new();
}

internal class LocationModel
{
    [JsonPropertyName("lat")]
    public double Latitude { get; set; }

    [JsonPropertyName("lng")]
    public double Longitude { get; set; }
}
