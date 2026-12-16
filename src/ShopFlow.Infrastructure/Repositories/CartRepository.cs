using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Domain.Entities;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Repositories;

public sealed class CartRepository(ShopFlowDbContext dbContext) : ICartRepository
{
    public Task<Cart?> GetByUserIdAsync(Guid userId, bool includeDetails = true, CancellationToken cancellationToken = default)
        => BuildQuery(includeDetails).FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

    public Task<Cart?> GetByGuestIdAsync(string guestId, bool includeDetails = true, CancellationToken cancellationToken = default)
        => BuildQuery(includeDetails).FirstOrDefaultAsync(c => c.GuestId == guestId, cancellationToken);

    public async Task AddAsync(Cart cart, CancellationToken cancellationToken = default)
        => await dbContext.Carts.AddAsync(cart, cancellationToken);

    public void Remove(Cart cart)
        => dbContext.Carts.Remove(cart);

    private IQueryable<Cart> BuildQuery(bool includeDetails)
    {
        IQueryable<Cart> query = dbContext.Carts;

        if (includeDetails)
        {
            query = query
                .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Inventory)
                .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Images);
        }

        return query;
    }
}