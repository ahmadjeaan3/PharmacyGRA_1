SET NOCOUNT ON;
SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
ORDER BY MigrationId;

SELECT
    OBJECT_ID(N'dbo.PrescriptionOrders') AS PrescriptionOrdersObjectId,
    OBJECT_ID(N'dbo.PrescriptionOrderItems') AS PrescriptionOrderItemsObjectId,
    OBJECT_ID(N'dbo.MedicationReminders') AS MedicationRemindersObjectId,
    OBJECT_ID(N'dbo.HomeTickerItems') AS HomeTickerItemsObjectId;
