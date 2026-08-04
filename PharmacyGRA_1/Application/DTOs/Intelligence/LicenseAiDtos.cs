using System.Text.Json.Serialization;

namespace PharmacyProjectGRA.Application.DTOs.Intelligence;

public sealed class LicenseAiHealthDto
{
    public string Status { get; set; } = string.Empty;
}

public sealed class LicenseAiVerificationResponseDto
{
    public bool Success { get; set; }

    [JsonPropertyName("is_readable")]
    public bool IsReadable { get; set; }

    [JsonPropertyName("rejection_reason")]
    public string? RejectionReason { get; set; }

    public LicenseAiExtractedDataDto? Extracted { get; set; }
    public LicenseAiNameMatchDto? Match { get; set; }

    [JsonPropertyName("request_id")]
    public string? RequestId { get; set; }

    [JsonPropertyName("latency_ms")]
    public long LatencyMs { get; set; }
}

public sealed class LicenseAiExtractedDataDto
{
    [JsonPropertyName("full_name")]
    public string? FullName { get; set; }

    [JsonPropertyName("parent_name")]
    public string? ParentName { get; set; }

    [JsonPropertyName("birth_place")]
    public string? BirthPlace { get; set; }

    [JsonPropertyName("birth_year")]
    public string? BirthYear { get; set; }

    [JsonPropertyName("registry_number")]
    public string? RegistryNumber { get; set; }

    [JsonPropertyName("registry_date")]
    public string? RegistryDate { get; set; }

    [JsonPropertyName("decree_number")]
    public string? DecreeNumber { get; set; }

    [JsonPropertyName("decree_date")]
    public string? DecreeDate { get; set; }

    [JsonPropertyName("document_serial_number")]
    public string? DocumentSerialNumber { get; set; }

    [JsonPropertyName("ocr_avg_confidence")]
    public double OcrAverageConfidence { get; set; }
}

public sealed class LicenseAiNameMatchDto
{
    [JsonPropertyName("registered_name")]
    public string RegisteredName { get; set; } = string.Empty;

    [JsonPropertyName("extracted_name")]
    public string? ExtractedName { get; set; }

    [JsonPropertyName("match_score")]
    public double MatchScore { get; set; }

    [JsonPropertyName("is_match")]
    public bool IsMatch { get; set; }

    public double Threshold { get; set; }
}
