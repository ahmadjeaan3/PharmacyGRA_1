using System.Text.Json.Serialization;

namespace PharmacyProjectGRA.Infrastructure.Integration;

internal class RoutingResponseModel
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("routes")]
    public List<RoutingRouteModel> Routes { get; set; } = [];
}

internal class RoutingRouteModel
{
    [JsonPropertyName("distance")]
    public double Distance { get; set; }

    [JsonPropertyName("duration")]
    public double Duration { get; set; }

    [JsonPropertyName("geometry")]
    public RoutingGeometryModel Geometry { get; set; } = new();
}

internal class RoutingGeometryModel
{
    [JsonPropertyName("coordinates")]
    public List<double[]> Coordinates { get; set; } = [];
}
