using ShopFlow.Domain.Entities;
using ShopFlow.Domain.Enums;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.UnitTests.Domain;

public sealed class InventoryTests
{
    [Fact]
    public void DecreaseStockForSale_WhenSufficientStock_ShouldDecreaseAndLogSaleMovement()
    {
        var productId = Guid.CreateVersion7();
        var orderId = Guid.CreateVersion7();
        var inventory = new Inventory(productId, initialQuantity: 10, criticalThreshold: 3);

        inventory.DecreaseStockForSale(4, orderId);

        Assert.Equal(6, inventory.QuantityOnHand);
        Assert.Equal(6, inventory.AvailableQuantity);
        Assert.Equal(2, inventory.Movements.Count);
        Assert.Contains(inventory.Movements, m =>
            m.MovementType == StockMovementType.Sale &&
            m.QuantityChange == -4 &&
            m.ReferenceId == orderId);
    }

    [Fact]
    public void DecreaseStockForSale_WhenInsufficientStock_ShouldThrowDomainException()
    {
        var inventory = new Inventory(Guid.CreateVersion7(), initialQuantity: 2);

        var ex = Assert.Throws<DomainException>(() =>
            inventory.DecreaseStockForSale(5, Guid.CreateVersion7()));

        Assert.Equal("INSUFFICIENT_STOCK", ex.Code);
        Assert.Equal(2, inventory.QuantityOnHand);
    }

    [Fact]
    public void RestoreStockFromCancellation_ShouldIncreaseStockAndLogReturnMovement()
    {
        var orderId = Guid.CreateVersion7();
        var inventory = new Inventory(Guid.CreateVersion7(), initialQuantity: 5);
        inventory.DecreaseStockForSale(3, orderId);

        inventory.RestoreStockFromCancellation(3, orderId);

        Assert.Equal(5, inventory.QuantityOnHand);
        Assert.Contains(inventory.Movements, m =>
            m.MovementType == StockMovementType.Return &&
            m.QuantityChange == 3);
    }
}