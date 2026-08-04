namespace PharmacyProjectGRA.Application.DTOs.Medicines;

public sealed class MedicineCatalogImportResultDto
{
    public Guid ImportId { get; set; }
    public bool AlreadyImported { get; set; }
    public bool DryRun { get; set; }
    public string SourceFileName { get; set; } = string.Empty;
    public string? SourceSheetName { get; set; }
    public int RowsRead { get; set; }
    public int DistinctRows { get; set; }
    public int InsertedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int UnchangedCount { get; set; }
    public int AmbiguousDuplicateCount { get; set; }
    public int ArabicNamesImportedCount { get; set; }
    public int AliasesImportedCount { get; set; }
    public DateTime CompletedAtUtc { get; set; }
    public IReadOnlyList<string> Warnings { get; set; } = [];
}
