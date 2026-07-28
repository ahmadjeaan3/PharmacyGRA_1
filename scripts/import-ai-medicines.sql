SET NOCOUNT ON;
SET XACT_ABORT ON;

CREATE TABLE #AiMedicines
(
    MedicineName nvarchar(1000) NULL,
    ActiveIngredient nvarchar(2000) NULL,
    Strength nvarchar(1000) NULL,
    DosageForm nvarchar(500) NULL,
    PackageSize nvarchar(500) NULL,
    Manufacturer nvarchar(1000) NULL,
    SourceName nvarchar(100) NULL
);

BULK INSERT #AiMedicines
FROM 'D:\Project_F\PharmacyGRA_1\tmp\ai-medicines-import.csv'
WITH
(
    FORMAT = 'CSV',
    FIRSTROW = 2,
    FIELDQUOTE = '"',
    CODEPAGE = '65001',
    TABLOCK
);

DECLARE @Actions TABLE (ActionName nvarchar(10) NOT NULL);

;WITH Cleaned AS
(
    SELECT
        LEFT(LTRIM(RTRIM(MedicineName)), 200) AS MedicineName,
        NULLIF(LEFT(LTRIM(RTRIM(ActiveIngredient)), 300), '') AS ActiveIngredient,
        NULLIF(LEFT(LTRIM(RTRIM(Strength)), 100), '') AS Strength,
        NULLIF(LEFT(LTRIM(RTRIM(DosageForm)), 100), '') AS DosageForm,
        NULLIF(LEFT(LTRIM(RTRIM(PackageSize)), 100), '') AS PackageSize,
        NULLIF(LEFT(LTRIM(RTRIM(Manufacturer)), 200), '') AS Manufacturer,
        ROW_NUMBER() OVER
        (
            PARTITION BY
                LOWER(LTRIM(RTRIM(MedicineName))),
                LOWER(ISNULL(LTRIM(RTRIM(ActiveIngredient)), '')),
                LOWER(ISNULL(LTRIM(RTRIM(Strength)), '')),
                LOWER(ISNULL(LTRIM(RTRIM(DosageForm)), '')),
                LOWER(ISNULL(LTRIM(RTRIM(Manufacturer)), ''))
            ORDER BY MedicineName
        ) AS RowNumber
    FROM #AiMedicines
    WHERE NULLIF(LTRIM(RTRIM(MedicineName)), '') IS NOT NULL
),
SourceRows AS
(
    SELECT MedicineName, ActiveIngredient, Strength, DosageForm, PackageSize, Manufacturer
    FROM Cleaned
    WHERE RowNumber = 1
)
MERGE dbo.Medicines WITH (HOLDLOCK) AS Target
USING SourceRows AS Source
ON LOWER(Target.Name) = LOWER(Source.MedicineName)
   AND LOWER(ISNULL(Target.ScientificName, '')) = LOWER(ISNULL(Source.ActiveIngredient, ''))
   AND LOWER(ISNULL(Target.Capacity, '')) = LOWER(ISNULL(Source.Strength, ''))
   AND LOWER(ISNULL(Target.DosageForm, '')) = LOWER(ISNULL(Source.DosageForm, ''))
   AND LOWER(ISNULL(Target.Manufacturer, '')) = LOWER(ISNULL(Source.Manufacturer, ''))
WHEN MATCHED THEN
    UPDATE SET
        Target.PackageSize = COALESCE(Target.PackageSize, Source.PackageSize),
        Target.Composition = COALESCE(Target.Composition, Source.ActiveIngredient),
        Target.Description = COALESCE(
            Target.Description,
            N'دواء مستورد من دليل الأدوية المحلي لخدمة البحث والمطابقة.'
        )
WHEN NOT MATCHED BY TARGET THEN
    INSERT
    (
        Id, Name, ScientificName, PurchasePrice, SellingPrice, QuantityInStock,
        Manufacturer, DosageForm, PackageSize, Capacity, Composition,
        Description, RequiresPrescription, CreatedAtUtc
    )
    VALUES
    (
        NEWID(), Source.MedicineName, Source.ActiveIngredient, 0, 0, 0,
        Source.Manufacturer, Source.DosageForm, Source.PackageSize, Source.Strength,
        Source.ActiveIngredient,
        N'دواء مستورد من دليل الأدوية المحلي لخدمة البحث والمطابقة.',
        0, SYSUTCDATETIME()
    )
OUTPUT $action INTO @Actions;

SELECT
    SUM(CASE WHEN ActionName = 'INSERT' THEN 1 ELSE 0 END) AS Inserted,
    SUM(CASE WHEN ActionName = 'UPDATE' THEN 1 ELSE 0 END) AS Updated,
    (SELECT COUNT(*) FROM dbo.Medicines) AS TotalMedicines
FROM @Actions;
