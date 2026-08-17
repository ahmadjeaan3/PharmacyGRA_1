using System.Text.Json.Serialization;

namespace PharmacyProjectGRA.Application.DTOs.Chat;

public class SmartPharmacyBotResponseDto
{
    [JsonPropertyName("answer")]
    public string Answer { get; set; } = string.Empty;

    [JsonPropertyName("sources")]
    public IReadOnlyList<SmartPharmacySourceDto> Sources { get; set; } = [];

    [JsonPropertyName("engine")]
    public string Engine { get; set; } = string.Empty;

    [JsonPropertyName("session_id")]
    public string SessionId { get; set; } = string.Empty;

    [JsonPropertyName("retrieval_confidence")]
    public string RetrievalConfidence { get; set; } = "none";

    [JsonPropertyName("requires_pharmacist")]
    public bool RequiresPharmacist { get; set; } = true;
}

public class SmartPharmacySourceDto
{
    [JsonPropertyName("source_id")]
    public int SourceId { get; set; }

    [JsonPropertyName("medicineName")]
    public string MedicineName { get; set; } = string.Empty;

    [JsonPropertyName("arabicName")]
    public string ArabicName { get; set; } = string.Empty;

    [JsonPropertyName("activeIngredient")]
    public string ActiveIngredient { get; set; } = string.Empty;

    [JsonPropertyName("strength")]
    public string Strength { get; set; } = string.Empty;

    [JsonPropertyName("form")]
    public string Form { get; set; } = string.Empty;

    [JsonPropertyName("manufacturer")]
    public string Manufacturer { get; set; } = string.Empty;

    [JsonPropertyName("package")]
    public string Package { get; set; } = string.Empty;

    [JsonPropertyName("source")]
    public string Source { get; set; } = string.Empty;

    [JsonPropertyName("documentType")]
    public string DocumentType { get; set; } = "product";

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("section")]
    public string Section { get; set; } = string.Empty;

    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("sourceUrl")]
    public string SourceUrl { get; set; } = string.Empty;

    [JsonPropertyName("updatedAt")]
    public string UpdatedAt { get; set; } = string.Empty;

    [JsonPropertyName("score")]
    public double Score { get; set; }

    [JsonPropertyName("rerank_score")]
    public double RerankScore { get; set; }
}
