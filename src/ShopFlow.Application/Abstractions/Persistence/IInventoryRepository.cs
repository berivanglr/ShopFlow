using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Abstractions.Persistence;

public interface IInventoryRepository
{
    Task<Inventory?> GetByProductIdAsync(Guid productId, bool includeMovements = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Inventory>> GetByProductIdsAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Inventory>> GetLowStockAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Inventory inventory, CancellationToken cancellationToken = default);
    void Remove(Inventory inventory);
}