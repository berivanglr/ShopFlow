using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Domain.Entities;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Repositories;

public sealed class InventoryRepository(ShopFlowDbContext dbContext) : IInventoryRepository
{
    public async Task<Inventory?> GetByProductIdAsync(
        Guid productId,
        bool includeMovements = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Inventory> query = dbContext.Inventories.Include(i => i.Product);

        if (includeMovements)
        {
            query = query.Include(i => i.Movements.OrderByDescending(m => m.CreatedAt));
        }

        return await query.FirstOrDefaultAsync(i => i.ProductId == productId, cancellationToken);
    }

    public async Task<IReadOnlyList<Inventory>> GetByProductIdsAsync(
        IEnumerable<Guid> productIds,
        CancellationToken cancellationToken = default)
    {
        var ids = productIds.Distinct().ToList();
        return await dbContext.Inventories
            .Include(i => i.Product)
            .Where(i => ids.Contains(i.ProductId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Inventory>> GetLowStockAsync(CancellationToken cancellationToken = default)
        => await dbContext.Inventories
            .AsNoTracking()
            .Include(i => i.Product)
            .Where(i => (i.QuantityOnHand - i.ReservedQuantity) <= i.CriticalThreshold)
            .OrderBy(i => i.QuantityOnHand - i.ReservedQuantity)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Inventory inventory, CancellationToken cancellationToken = default)
        => await dbContext.Inventories.AddAsync(inventory, cancellationToken);

    public void Remove(Inventory inventory)
        => dbContext.Inventories.Remove(inventory);
}