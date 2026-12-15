using ShopFlow.Domain.Enums;

namespace ShopFlow.Application.DTOs.Catalog;

public sealed record AdjustStockRequest(int Quantity, string Reason);

public sealed record UpdateStockThresholdRequest(int CriticalThreshold);

public sealed record StockMovementDto(
    Guid Id,
    StockMovementType MovementType,
    int QuantityChange,
    int StockAfterMovement,
    string Reason,
    Guid? ReferenceId,
    DateTime CreatedAt);

public sealed record InventoryDetailDto(
    Guid InventoryId,
    Guid ProductId,
    string ProductName,
    string ProductSku,
    int QuantityOnHand,
    int ReservedQuantity,
    int AvailableQuantity,
    int CriticalThreshold,
    bool IsLowStock,
    IReadOnlyList<StockMovementDto> RecentMovements);

public sealed record LowStockAlertDto(
    Guid ProductId,
    string ProductName,
    string ProductSku,
    int AvailableQuantity,
    int CriticalThreshold);