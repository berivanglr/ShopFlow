using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;
using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Services;

public sealed class InventoryService(
    IInventoryRepository inventoryRepository,
    IUnitOfWork unitOfWork) : IInventoryService
{
    public async Task<Result<InventoryDetailDto>> GetByProductIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var inventory = await inventoryRepository.GetByProductIdAsync(productId, includeMovements: true, cancellationToken);
        if (inventory is null)
            return Result.Failure<InventoryDetailDto>(Error.NotFound("INVENTORY_NOT_FOUND", "Bu ürüne ait stok kaydı bulunamadı."));

        return Result.Success(MapToDetail(inventory));
    }

    public async Task<Result<IReadOnlyList<LowStockAlertDto>>> GetLowStockAlertsAsync(CancellationToken cancellationToken = default)
    {
        var lowStocks = await inventoryRepository.GetLowStockAsync(cancellationToken);

        var alerts = lowStocks
            .Select(i => new LowStockAlertDto(
                i.ProductId,
                i.Product.Name,
                i.Product.Sku,
                i.AvailableQuantity,
                i.CriticalThreshold))
            .ToList();

        return Result.Success<IReadOnlyList<LowStockAlertDto>>(alerts);
    }

    public async Task<Result<InventoryDetailDto>> AddStockAsync(
        Guid productId,
        AdjustStockRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Quantity <= 0)
            return Result.Failure<InventoryDetailDto>(Error.Validation("INVALID_QUANTITY", "Eklenecek stok miktarı 0'dan büyük olmalıdır."));

        var inventory = await inventoryRepository.GetByProductIdAsync(productId, includeMovements: true, cancellationToken);
        if (inventory is null)
            return Result.Failure<InventoryDetailDto>(Error.NotFound("INVENTORY_NOT_FOUND", "Stok kaydı bulunamadı."));

        inventory.AddStock(request.Quantity, request.Reason);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(MapToDetail(inventory));
    }

    public async Task<Result<InventoryDetailDto>> AdjustStockAsync(
        Guid productId,
        AdjustStockRequest request,
        CancellationToken cancellationToken = default)
    {
        var inventory = await inventoryRepository.GetByProductIdAsync(productId, includeMovements: true, cancellationToken);
        if (inventory is null)
            return Result.Failure<InventoryDetailDto>(Error.NotFound("INVENTORY_NOT_FOUND", "Stok kaydı bulunamadı."));

        inventory.AdjustStock(request.Quantity, request.Reason);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(MapToDetail(inventory));
    }

    public async Task<Result<InventoryDetailDto>> UpdateCriticalThresholdAsync(
        Guid productId,
        UpdateStockThresholdRequest request,
        CancellationToken cancellationToken = default)
    {
        var inventory = await inventoryRepository.GetByProductIdAsync(productId, includeMovements: true, cancellationToken);
        if (inventory is null)
            return Result.Failure<InventoryDetailDto>(Error.NotFound("INVENTORY_NOT_FOUND", "Stok kaydı bulunamadı."));

        inventory.UpdateCriticalThreshold(request.CriticalThreshold);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(MapToDetail(inventory));
    }

    private static InventoryDetailDto MapToDetail(Inventory inventory)
    {
        var movements = inventory.Movements
            .OrderByDescending(m => m.CreatedAt)
            .Take(50)
            .Select(m => new StockMovementDto(
                m.Id,
                m.MovementType,
                m.QuantityChange,
                m.StockAfterMovement,
                m.Reason,
                m.ReferenceId,
                m.CreatedAt))
            .ToList();

        return new InventoryDetailDto(
            inventory.Id,
            inventory.ProductId,
            inventory.Product.Name,
            inventory.Product.Sku,
            inventory.QuantityOnHand,
            inventory.ReservedQuantity,
            inventory.AvailableQuantity,
            inventory.CriticalThreshold,
            inventory.IsLowStock(),
            movements);
    }
}