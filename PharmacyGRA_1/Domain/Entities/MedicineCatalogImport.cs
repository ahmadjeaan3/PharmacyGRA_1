using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class MedicineCatalogImport : BaseEntity
{
    public Guid ImportedByUserId { get; set; }
    public string SourceFileName { get; set; } = string.Empty;
    public string SourceSha256 { get; set; } = string.Empty;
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
}

