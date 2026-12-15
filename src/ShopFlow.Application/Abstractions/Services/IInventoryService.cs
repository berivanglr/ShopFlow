using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;

namespace ShopFlow.Application.Abstractions.Services;

public interface IInventoryService
{
    Task<Result<InventoryDetailDto>> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<LowStockAlertDto>>> GetLowStockAlertsAsync(CancellationToken cancellationToken = default);
    Task<Result<InventoryDetailDto>> AddStockAsync(Guid productId, AdjustStockRequest request, CancellationToken cancellationToken = default);
    Task<Result<InventoryDetailDto>> AdjustStockAsync(Guid productId, AdjustStockRequest request, CancellationToken cancellationToken = default);
    Task<Result<InventoryDetailDto>> UpdateCriticalThresholdAsync(Guid productId, UpdateStockThresholdRequest request, CancellationToken cancellationToken = default);
}