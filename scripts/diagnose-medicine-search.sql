SET NOCOUNT ON;

SELECT TOP (10)
    sh.CreatedAtUtc,
    sh.Query,
    sh.Latitude,
    sh.Longitude,
    sh.UserId,
    sh.ResultCount
FROM dbo.SearchHistories sh
WHERE sh.SearchType LIKE '%Medicine%'
ORDER BY sh.CreatedAtUtc DESC;

SELECT TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_NAME LIKE '%Pharmac%' OR TABLE_NAME LIKE '%Invent%';

SELECT TOP (30)
    m.Id AS MedicineId,
    m.Name,
    m.ScientificName,
    m.Capacity,
    i.Id AS InventoryId,
    i.PharmacyProfileId,
    p.PharmacyName,
    i.QuantityAvailable,
    i.IsAvailable,
    p.IsApproved,
    p.Latitude,
    p.Longitude
FROM dbo.InventoryItems i
INNER JOIN dbo.Medicines m ON m.Id = i.MedicineId
INNER JOIN dbo.Pharmacies p ON p.Id = i.PharmacyProfileId
ORDER BY i.CreatedAtUtc DESC;

SELECT
    COUNT(*) AS Pharmacies,
    SUM(CASE WHEN IsApproved = 1 THEN 1 ELSE 0 END) AS ApprovedPharmacies,
    SUM(CASE WHEN Latitude IS NOT NULL AND Longitude IS NOT NULL THEN 1 ELSE 0 END) AS LocatedPharmacies
FROM dbo.Pharmacies;
