using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Abstractions.Persistence;

public interface ICartRepository
{
    Task<Cart?> GetByUserIdAsync(Guid userId, bool includeDetails = true, CancellationToken cancellationToken = default);
    Task<Cart?> GetByGuestIdAsync(string guestId, bool includeDetails = true, CancellationToken cancellationToken = default);
    Task AddAsync(Cart cart, CancellationToken cancellationToken = default);
    void Remove(Cart cart);
}