using System.Text.Json.Serialization;

namespace PharmacyProjectGRA.Application.DTOs.Intelligence;

public sealed class DrugSearchHealthDto
{
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("drugs_loaded")]
    public int DrugsLoaded { get; set; }
}

public sealed class DrugSearchResponseDto
{
    public string Status { get; set; } = string.Empty;
    public string Query { get; set; } = string.Empty;
    public IReadOnlyList<DrugSearchMatchDto> Matches { get; set; } = [];

    [JsonPropertyName("keyboard_suggestion")]
    public string? KeyboardSuggestion { get; set; }

    [JsonPropertyName("keyboard_matches")]
    public IReadOnlyList<DrugSearchMatchDto> KeyboardMatches { get; set; } = [];

    public string Message { get; set; } = string.Empty;
}

public sealed class DrugSearchMatchDto
{
    public string Name { get; set; } = string.Empty;
    public double Score { get; set; }
    public IReadOnlyList<string> Variants { get; set; } = [];
}
