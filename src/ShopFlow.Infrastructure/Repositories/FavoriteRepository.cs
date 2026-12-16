using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Domain.Entities;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Repositories;

public sealed class FavoriteRepository(ShopFlowDbContext dbContext) : IFavoriteRepository
{
    public Task<Favorite?> GetByUserAndProductAsync(
        Guid userId,
        Guid productId,
        CancellationToken cancellationToken = default)
        => dbContext.Favorites
            .FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == productId, cancellationToken);

    public async Task<IReadOnlyList<Favorite>> GetByUserWithProductsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
        => await dbContext.Favorites
            .AsNoTracking()
            .Include(f => f.Product)
                .ThenInclude(p => p.Category)
            .Include(f => f.Product)
                .ThenInclude(p => p.Inventory)
            .Include(f => f.Product)
                .ThenInclude(p => p.Images)
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetProductIdsByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
        => await dbContext.Favorites
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .Select(f => f.ProductId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Favorite favorite, CancellationToken cancellationToken = default)
        => await dbContext.Favorites.AddAsync(favorite, cancellationToken);

    public void Remove(Favorite favorite)
        => dbContext.Favorites.Remove(favorite);
}