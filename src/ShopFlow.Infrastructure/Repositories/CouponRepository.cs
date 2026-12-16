using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Domain.Entities;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Repositories;

public sealed class CouponRepository(ShopFlowDbContext dbContext) : ICouponRepository
{
    public Task<Coupon?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Coupons.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Coupon?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
        => dbContext.Coupons.FirstOrDefaultAsync(c => c.Code == code, cancellationToken);

    public async Task<IReadOnlyList<Coupon>> GetAllAsync(CancellationToken cancellationToken = default)
        => await dbContext.Coupons.AsNoTracking().ToListAsync(cancellationToken);

    public Task<bool> ExistsByCodeAsync(string code, Guid? excludeId = null, CancellationToken cancellationToken = default)
        => dbContext.Coupons.AnyAsync(
            c => c.Code == code && (!excludeId.HasValue || c.Id != excludeId.Value),
            cancellationToken);

    public async Task AddAsync(Coupon coupon, CancellationToken cancellationToken = default)
        => await dbContext.Coupons.AddAsync(coupon, cancellationToken);

    public void Remove(Coupon coupon)
        => dbContext.Coupons.Remove(coupon);
}