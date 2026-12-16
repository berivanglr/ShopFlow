using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Domain.Entities;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Repositories;

public sealed class AddressRepository(ShopFlowDbContext dbContext) : IAddressRepository
{
    public async Task<IReadOnlyList<Address>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => await dbContext.Addresses
            .Where(a => a.UserId == userId)
            .ToListAsync(cancellationToken);

    public Task<Address?> GetByIdForUserAsync(Guid addressId, Guid userId, CancellationToken cancellationToken = default)
        => dbContext.Addresses
            .FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId, cancellationToken);

    public async Task AddAsync(Address address, CancellationToken cancellationToken = default)
        => await dbContext.Addresses.AddAsync(address, cancellationToken);

    public void Remove(Address address)
        => dbContext.Addresses.Remove(address);
}