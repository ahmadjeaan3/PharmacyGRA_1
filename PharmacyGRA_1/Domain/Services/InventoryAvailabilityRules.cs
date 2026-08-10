using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Domain.Services;

public static class InventoryAvailabilityRules
{
    public static bool IsExpired(DateTime? expiryDateUtc, DateTime utcNow) =>
        expiryDateUtc.HasValue && expiryDateUtc.Value.Date < utcNow.Date;

    public static bool IsSellable(InventoryItem inventoryItem, DateTime utcNow) =>
        inventoryItem.IsAvailable &&
        inventoryItem.Quantity > 0 &&
        !IsExpired(inventoryItem.ExpiryDateUtc, utcNow);

    public static string GetStockStatus(InventoryItem inventoryItem, DateTime utcNow)
    {
        if (IsExpired(inventoryItem.ExpiryDateUtc, utcNow))
        {
            return InventoryStockStatuses.Expired;
        }

        if (!inventoryItem.IsAvailable || inventoryItem.Quantity <= 0)
        {
            return InventoryStockStatuses.OutOfStock;
        }

        if (inventoryItem.LowStockThreshold > 0 && inventoryItem.Quantity <= inventoryItem.LowStockThreshold)
        {
            return InventoryStockStatuses.LowStock;
        }

        return InventoryStockStatuses.InStock;
    }
}
