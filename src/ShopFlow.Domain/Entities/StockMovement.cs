using ShopFlow.Domain.Common;
using ShopFlow.Domain.Enums;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class StockMovement : IAuditableEntity
{
    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public Guid InventoryId { get; private set; }
    public Inventory Inventory { get; private set; } = null!;

    public StockMovementType MovementType { get; private set; }
    public int QuantityChange { get; private set; } // Girişlerde (+), çıkışlarda (-)
    public int StockAfterMovement { get; private set; }
    public string Reason { get; private set; }
    public Guid? ReferenceId { get; private set; } // Örn: OrderId

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private StockMovement()
    {
        Reason = null!;
    }

    internal StockMovement(
        Guid inventoryId,
        StockMovementType movementType,
        int quantityChange,
        int stockAfterMovement,
        string reason,
        Guid? referenceId = null)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Stok hareketi açıklaması boş olamaz.", "STOCK_MOVEMENT_REASON_REQUIRED");

        InventoryId = inventoryId;
        MovementType = movementType;
        QuantityChange = quantityChange;
        StockAfterMovement = stockAfterMovement;
        Reason = reason.Trim();
        ReferenceId = referenceId;
    }

    public void SetCreated(DateTime utcNow) => CreatedAt = utcNow;
    public void SetUpdated(DateTime utcNow) => UpdatedAt = utcNow;
}