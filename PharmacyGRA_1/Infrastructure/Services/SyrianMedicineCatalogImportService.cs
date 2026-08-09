using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Medicines;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public sealed partial class SyrianMedicineCatalogImportService(PharmacyDbContext context)
    : IMedicineCatalogImportService
{
    private const long MaximumFileSizeBytes = 20 * 1024 * 1024;
    private const int MaximumRows = 50_000;

    public async Task<MedicineCatalogImportResultDto> ImportAsync(
        Guid adminUserId,
        string sourceFileName,
        Stream source,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        if (!sourceFileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Only .xlsx Syrian medicine catalog files are supported.");
        }

        await using var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length == 0 || buffer.Length > MaximumFileSizeBytes)
        {
            throw new InvalidOperationException("The medicine catalog must be a non-empty Excel file smaller than 20 MB.");
        }

        var hash = Convert.ToHexString(SHA256.HashData(buffer.GetBuffer().AsSpan(0, checked((int)buffer.Length))));
        var previousImport = await context.MedicineCatalogImports
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.SourceSha256 == hash, cancellationToken);
        if (previousImport is not null && !dryRun)
        {
            return MapResult(previousImport, true,
                ["تم استيراد الملف نفسه سابقاً؛ لم تُكرر أي بيانات."]);
        }

        buffer.Position = 0;
        var parsed = ParseWorkbook(buffer);
        var warnings = new List<string>();
        if (parsed.AmbiguousDuplicateCount > 0)
        {
            warnings.Add($"يحتوي الملف على {parsed.AmbiguousDuplicateCount} مفتاح دواء مكرر بأسعار مختلفة؛ حُفظ أول ظهور ولم تُستبدل أسعار السجلات المطابقة لهذه المفاتيح.");
        }

        var existingMedicines = await context.Medicines
            .Include(x => x.Aliases)
            .OrderBy(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var lookup = existingMedicines
            .GroupBy(CreateCatalogKey)
            .ToDictionary(x => x.Key, x => x.ToList(), StringComparer.Ordinal);
        var duplicatedDatabaseKeys = lookup.Count(x => x.Value.Count > 1);
        if (duplicatedDatabaseKeys > 0)
        {
            warnings.Add($"توجد {duplicatedDatabaseKeys} مجموعة مكررة مسبقاً في قاعدة البيانات؛ تم تحديث الحقول العربية لجميع السجلات المتطابقة دون حذف أي بيانات.");
        }

        var inserted = 0;
        var updated = 0;
        var unchanged = 0;
        var arabicNamesImported = 0;
        var aliasesImported = 0;

        foreach (var sourceRow in parsed.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!lookup.TryGetValue(sourceRow.CatalogKey, out var candidates))
            {
                var medicine = CreateMedicine(sourceRow);
                await context.Medicines.AddAsync(medicine, cancellationToken);
                lookup[sourceRow.CatalogKey] = [medicine];
                inserted++;
                if (medicine.ArabicName is not null)
                {
                    arabicNamesImported++;
                }
                aliasesImported += AddAliases(medicine, sourceRow.Aliases);
                continue;
            }

            var existing = candidates[0];
            var changed = UpdateMedicine(existing, sourceRow, parsed.AmbiguousKeys.Contains(sourceRow.CatalogKey));
            if (sourceRow.ArabicName is not null && changed.ArabicNameChanged)
            {
                arabicNamesImported++;
            }
            var addedAliases = AddAliases(existing, sourceRow.Aliases);
            aliasesImported += addedAliases;
            var anyCandidateChanged = changed.AnyChange || addedAliases > 0;

            foreach (var duplicate in candidates.Skip(1))
            {
                var duplicateChanged = UpdateLocalization(duplicate, sourceRow);
                if (sourceRow.ArabicName is not null && duplicateChanged.ArabicNameChanged)
                {
                    arabicNamesImported++;
                }
                var duplicateAliases = AddAliases(duplicate, sourceRow.Aliases);
                aliasesImported += duplicateAliases;
                anyCandidateChanged |= duplicateChanged.AnyChange || duplicateAliases > 0;
            }

            if (anyCandidateChanged)
            {
                updated++;
            }
            else
            {
                unchanged++;
            }
        }

        var completedAt = DateTime.UtcNow;
        if (dryRun)
        {
            return new MedicineCatalogImportResultDto
            {
                DryRun = true,
                SourceFileName = Path.GetFileName(sourceFileName),
                SourceSheetName = parsed.SheetName,
                RowsRead = parsed.RowsRead,
                DistinctRows = parsed.Rows.Count,
                InsertedCount = inserted,
                UpdatedCount = updated,
                UnchangedCount = unchanged,
                AmbiguousDuplicateCount = parsed.AmbiguousDuplicateCount,
                ArabicNamesImportedCount = arabicNamesImported,
                AliasesImportedCount = aliasesImported,
                CompletedAtUtc = completedAt,
                Warnings = warnings
            };
        }

        var audit = new MedicineCatalogImport
        {
            ImportedByUserId = adminUserId,
            SourceFileName = Path.GetFileName(sourceFileName),
            SourceSha256 = hash,
            SourceSheetName = parsed.SheetName,
            RowsRead = parsed.RowsRead,
            DistinctRows = parsed.Rows.Count,
            InsertedCount = inserted,
            UpdatedCount = updated,
            UnchangedCount = unchanged,
            AmbiguousDuplicateCount = parsed.AmbiguousDuplicateCount,
            ArabicNamesImportedCount = arabicNamesImported,
            AliasesImportedCount = aliasesImported,
            CompletedAtUtc = completedAt
        };
        await context.MedicineCatalogImports.AddAsync(audit, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return MapResult(audit, false, warnings);
    }

    private static ParsedCatalog ParseWorkbook(Stream source)
    {
        try
        {
            using var workbook = new XLWorkbook(source);
            var worksheet = workbook.Worksheets.FirstOrDefault()
                ?? throw new InvalidOperationException("The Excel file does not contain any worksheet.");
            var headerRow = worksheet.FirstRowUsed()
                ?? throw new InvalidOperationException("The Excel worksheet is empty.");
            var headerMap = headerRow.CellsUsed()
                .Select(cell => new { Name = NormalizeHeader(cell.GetString()), Column = cell.Address.ColumnNumber })
                .Where(x => x.Name.Length > 0)
                .GroupBy(x => x.Name)
                .ToDictionary(x => x.Key, x => x.First().Column, StringComparer.Ordinal);

            var nameColumn = RequireColumn(headerMap, "الدواء", "اسم الدواء", "medicine", "medicinename", "name");
            var purchaseColumn = FindColumn(headerMap, "شراء", "سعر الشراء", "purchase", "purchaseprice");
            var sellingColumn = FindColumn(headerMap, "مبيع", "سعر المبيع", "selling", "sellingprice");
            var formColumn = FindColumn(headerMap, "الشكل", "الشكل الصيدلاني", "form", "dosageform");
            var packageColumn = FindColumn(headerMap, "عبوه", "العبوه", "package", "packagesize");
            var capacityColumn = FindColumn(headerMap, "سعه", "السعه", "capacity", "strength");
            var manufacturerColumn = FindColumn(headerMap, "معمل", "المعمل", "manufacturer");
            var compositionColumn = FindColumn(headerMap, "التركيب", "الاسم العلمي", "composition", "scientificname");
            var arabicNameColumn = FindColumn(
                headerMap,
                "الاسم العربي",
                "الاسم بالعربي",
                "اسم الدواء بالعربي",
                "arabicname");
            var arabicScientificColumn = FindColumn(headerMap, "الاسم العلمي العربي", "arabicscientificname");
            var aliasesColumn = FindColumn(headerMap, "المرادفات", "الاسماء البديله", "aliases");

            var rows = new Dictionary<string, CatalogRow>(StringComparer.Ordinal);
            var ambiguousKeys = new HashSet<string>(StringComparer.Ordinal);
            var rowsRead = 0;

            foreach (var row in worksheet.RowsUsed().Where(x => x.RowNumber() > headerRow.RowNumber()))
            {
                var name = ReadText(row, nameColumn);
                if (name is null)
                {
                    continue;
                }

                rowsRead++;
                if (rowsRead > MaximumRows)
                {
                    throw new InvalidOperationException($"The catalog exceeds the maximum of {MaximumRows:N0} data rows.");
                }

                var composition = ReadText(row, compositionColumn);
                var sourceRow = new CatalogRow(
                    Name: name,
                    ArabicName: ReadText(row, arabicNameColumn),
                    ScientificName: composition,
                    ArabicScientificName: ReadText(row, arabicScientificColumn),
                    PurchasePrice: ReadDecimal(row, purchaseColumn),
                    SellingPrice: ReadDecimal(row, sellingColumn),
                    DosageForm: ReadText(row, formColumn),
                    PackageSize: ReadText(row, packageColumn),
                    Capacity: ReadText(row, capacityColumn),
                    Manufacturer: ReadText(row, manufacturerColumn),
                    Composition: composition,
                    Aliases: ParseAliases(ReadText(row, aliasesColumn)));

                sourceRow = sourceRow with { CatalogKey = CreateCatalogKey(sourceRow) };
                if (rows.TryGetValue(sourceRow.CatalogKey, out var previous))
                {
                    if (previous.PurchasePrice != sourceRow.PurchasePrice || previous.SellingPrice != sourceRow.SellingPrice)
                    {
                        ambiguousKeys.Add(sourceRow.CatalogKey);
                    }
                    continue;
                }

                rows[sourceRow.CatalogKey] = sourceRow;
            }

            return new ParsedCatalog(
                worksheet.Name,
                rowsRead,
                rows.Values.ToList(),
                ambiguousKeys);
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException("The uploaded Excel file could not be read as a Syrian medicine catalog.", exception);
        }
    }

    private static Medicine CreateMedicine(CatalogRow row) =>
        new()
        {
            Name = row.Name,
            ArabicName = row.ArabicName,
            ArabicNameNormalized = NormalizeOrNull(row.ArabicName),
            ScientificName = row.ScientificName,
            ArabicScientificName = row.ArabicScientificName,
            ArabicScientificNameNormalized = NormalizeOrNull(row.ArabicScientificName),
            PurchasePrice = row.PurchasePrice,
            SellingPrice = row.SellingPrice,
            QuantityInStock = 0,
            Manufacturer = row.Manufacturer,
            DosageForm = row.DosageForm,
            PackageSize = row.PackageSize,
            Capacity = row.Capacity,
            Composition = row.Composition,
            Description = "دواء مستورد من دليل الأدوية السوري المعتمد.",
            RequiresPrescription = false
        };

    private static UpdateState UpdateMedicine(Medicine medicine, CatalogRow row, bool hasAmbiguousPrice)
    {
        var anyChange = false;
        if (TryUpdate(medicine.ScientificName, row.ScientificName, out var scientificName))
        {
            medicine.ScientificName = scientificName;
            anyChange = true;
        }
        if (TryUpdate(medicine.Manufacturer, row.Manufacturer, out var manufacturer))
        {
            medicine.Manufacturer = manufacturer;
            anyChange = true;
        }
        if (TryUpdate(medicine.DosageForm, row.DosageForm, out var dosageForm))
        {
            medicine.DosageForm = dosageForm;
            anyChange = true;
        }
        if (TryUpdate(medicine.PackageSize, row.PackageSize, out var packageSize))
        {
            medicine.PackageSize = packageSize;
            anyChange = true;
        }
        if (TryUpdate(medicine.Capacity, row.Capacity, out var capacity))
        {
            medicine.Capacity = capacity;
            anyChange = true;
        }
        if (TryUpdate(medicine.Composition, row.Composition, out var composition))
        {
            medicine.Composition = composition;
            anyChange = true;
        }

        if (!hasAmbiguousPrice)
        {
            if (medicine.PurchasePrice != row.PurchasePrice)
            {
                medicine.PurchasePrice = row.PurchasePrice;
                anyChange = true;
            }
            if (medicine.SellingPrice != row.SellingPrice)
            {
                medicine.SellingPrice = row.SellingPrice;
                anyChange = true;
            }
        }

        var localization = UpdateLocalization(medicine, row);
        anyChange |= localization.AnyChange;

        return new UpdateState(anyChange, localization.ArabicNameChanged);
    }

    private static UpdateState UpdateLocalization(Medicine medicine, CatalogRow row)
    {
        var anyChange = false;
        var arabicNameChanged = false;
        if (row.ArabicName is not null && medicine.ArabicName != row.ArabicName)
        {
            medicine.ArabicName = row.ArabicName;
            medicine.ArabicNameNormalized = NormalizeOrNull(row.ArabicName);
            anyChange = true;
            arabicNameChanged = true;
        }
        if (row.ArabicScientificName is not null && medicine.ArabicScientificName != row.ArabicScientificName)
        {
            medicine.ArabicScientificName = row.ArabicScientificName;
            medicine.ArabicScientificNameNormalized = NormalizeOrNull(row.ArabicScientificName);
            anyChange = true;
        }

        return new UpdateState(anyChange, arabicNameChanged);
    }

    private static bool TryUpdate(string? current, string? source, out string? updated)
    {
        updated = current;
        if (source is null || current == source)
        {
            return false;
        }
        updated = source;
        return true;
    }

    private int AddAliases(Medicine medicine, IReadOnlyList<string> aliases)
    {
        var added = 0;
        foreach (var value in aliases)
        {
            var normalized = MedicineNameNormalizer.Normalize(value);
            if (normalized.Length == 0 || medicine.Aliases.Any(x => x.NormalizedValue == normalized))
            {
                continue;
            }

            var alias = new MedicineAlias
            {
                MedicineId = medicine.Id,
                Value = value,
                NormalizedValue = normalized,
                Language = ContainsArabic(value) ? MedicineAliasLanguages.Arabic : MedicineAliasLanguages.English,
                AliasType = MedicineAliasTypes.TradeName,
                Source = MedicineAliasSources.OfficialCatalog,
                IsVerified = true
            };
            medicine.Aliases.Add(alias);
            if (context.Entry(medicine).State != EntityState.Added)
            {
                context.MedicineAliases.Add(alias);
            }
            added++;
        }
        return added;
    }

    private static string CreateCatalogKey(Medicine medicine) => CreateCatalogKey(
        medicine.Name,
        medicine.DosageForm,
        medicine.PackageSize,
        medicine.Capacity,
        medicine.Manufacturer,
        medicine.Composition ?? medicine.ScientificName);

    private static string CreateCatalogKey(CatalogRow row) => CreateCatalogKey(
        row.Name,
        row.DosageForm,
        row.PackageSize,
        row.Capacity,
        row.Manufacturer,
        row.Composition ?? row.ScientificName);

    private static string CreateCatalogKey(params string?[] parts) =>
        string.Join('\u001f', parts.Select(MedicineNameNormalizer.Normalize));

    private static string NormalizeHeader(string value) => MedicineNameNormalizer.Normalize(value).Replace(" ", string.Empty);

    private static int RequireColumn(IReadOnlyDictionary<string, int> headers, params string[] names) =>
        FindColumn(headers, names) ?? throw new InvalidOperationException($"The required medicine-name column was not found. Expected one of: {string.Join(", ", names)}.");

    private static int? FindColumn(IReadOnlyDictionary<string, int> headers, params string[] names)
    {
        foreach (var name in names)
        {
            if (headers.TryGetValue(NormalizeHeader(name), out var column))
            {
                return column;
            }
        }
        return null;
    }

    private static string? ReadText(IXLRow row, int? column)
    {
        if (!column.HasValue)
        {
            return null;
        }
        var value = WhitespaceRegex().Replace(row.Cell(column.Value).GetString().Trim(), " ");
        return value.Length == 0 ? null : value;
    }

    private static decimal ReadDecimal(IXLRow row, int? column)
    {
        if (!column.HasValue)
        {
            return 0;
        }
        var cell = row.Cell(column.Value);
        if (cell.TryGetValue<decimal>(out var numeric))
        {
            return Math.Max(0, numeric);
        }
        return decimal.TryParse(cell.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
            ? Math.Max(0, parsed)
            : 0;
    }

    private static IReadOnlyList<string> ParseAliases(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split(['|', ';', '؛', '،', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(x => x.Length <= 500)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

    private static bool ContainsArabic(string value) => value.Any(character => character is >= '\u0600' and <= '\u06ff');

    private static string? NormalizeOrNull(string? value)
    {
        var normalized = MedicineNameNormalizer.Normalize(value);
        return normalized.Length == 0 ? null : normalized;
    }

    private static MedicineCatalogImportResultDto MapResult(
        MedicineCatalogImport import,
        bool alreadyImported,
        IReadOnlyList<string> warnings) =>
        new()
        {
            ImportId = import.Id,
            AlreadyImported = alreadyImported,
            DryRun = false,
            SourceFileName = import.SourceFileName,
            SourceSheetName = import.SourceSheetName,
            RowsRead = import.RowsRead,
            DistinctRows = import.DistinctRows,
            InsertedCount = import.InsertedCount,
            UpdatedCount = import.UpdatedCount,
            UnchangedCount = import.UnchangedCount,
            AmbiguousDuplicateCount = import.AmbiguousDuplicateCount,
            ArabicNamesImportedCount = import.ArabicNamesImportedCount,
            AliasesImportedCount = import.AliasesImportedCount,
            CompletedAtUtc = import.CompletedAtUtc,
            Warnings = warnings
        };

    private sealed record CatalogRow(
        string Name,
        string? ArabicName,
        string? ScientificName,
        string? ArabicScientificName,
        decimal PurchasePrice,
        decimal SellingPrice,
        string? DosageForm,
        string? PackageSize,
        string? Capacity,
        string? Manufacturer,
        string? Composition,
        IReadOnlyList<string> Aliases)
    {
        public string CatalogKey { get; init; } = string.Empty;
    }

    private sealed record ParsedCatalog(
        string SheetName,
        int RowsRead,
        IReadOnlyList<CatalogRow> Rows,
        IReadOnlySet<string> AmbiguousKeys)
    {
        public int AmbiguousDuplicateCount => AmbiguousKeys.Count;
    }

    private readonly record struct UpdateState(bool AnyChange, bool ArabicNameChanged);

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
