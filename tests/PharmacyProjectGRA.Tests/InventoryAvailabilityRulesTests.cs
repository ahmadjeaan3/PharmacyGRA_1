using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Domain.Services;

namespace PharmacyProjectGRA.Tests;

public class InventoryAvailabilityRulesTests
{
    private static readonly DateTime NowUtc = new(2026, 8, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Expired_item_is_not_sellable_and_has_expired_status()
    {
        var item = CreateItem(expiryDateUtc: new DateTime(2026, 8, 9));

        Assert.False(InventoryAvailabilityRules.IsSellable(item, NowUtc));
        Assert.Equal(InventoryStockStatuses.Expired, InventoryAvailabilityRules.GetStockStatus(item, NowUtc));
    }

    [Fact]
    public void Item_expiring_today_remains_sellable_until_the_day_ends()
    {
        var item = CreateItem(expiryDateUtc: new DateTime(2026, 8, 10));

        Assert.True(InventoryAvailabilityRules.IsSellable(item, NowUtc));
        Assert.Equal(InventoryStockStatuses.InStock, InventoryAvailabilityRules.GetStockStatus(item, NowUtc));
    }

    [Fact]
    public void Expired_status_takes_precedence_over_quantity_status()
    {
        var item = CreateItem(expiryDateUtc: new DateTime(2026, 8, 1), quantity: 0);

        Assert.Equal(InventoryStockStatuses.Expired, InventoryAvailabilityRules.GetStockStatus(item, NowUtc));
    }

    private static InventoryItem CreateItem(DateTime? expiryDateUtc, int quantity = 20) => new()
    {
        IsAvailable = true,
        Quantity = quantity,
        LowStockThreshold = 5,
        ExpiryDateUtc = expiryDateUtc
    };
}
