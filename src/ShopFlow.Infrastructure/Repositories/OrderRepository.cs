using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Orders;
using ShopFlow.Domain.Entities;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Repositories;

public sealed class OrderRepository(ShopFlowDbContext dbContext) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(
        Guid id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Order> query = dbContext.Orders;

        if (includeDetails)
        {
            query = query
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Images)
                .Include(o => o.Payments);
        }

        return await query.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default)
        => dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Images)
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, cancellationToken);

    public async Task<PagedResult<Order>> GetPagedByUserAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 50);

        var query = dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);

        return new PagedResult<Order>(items, page, size, totalCount);
    }

    public async Task<PagedResult<Order>> GetPagedForAdminAsync(
        OrderFilterQuery filter,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.PageNumber);
        var size = Math.Clamp(filter.PageSize, 1, 50);

        IQueryable<Order> query = dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Items);

        if (filter.Status.HasValue)
            query = query.Where(o => o.Status == filter.Status.Value);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLowerInvariant();
            query = query.Where(o =>
                o.OrderNumber.ToLower().Contains(search) ||
                o.ShippingAddress.RecipientName.ToLower().Contains(search));
        }

        if (filter.FromDate.HasValue)
            query = query.Where(o => o.CreatedAt >= DateTime.SpecifyKind(filter.FromDate.Value, DateTimeKind.Utc));

        if (filter.ToDate.HasValue)
            query = query.Where(o => o.CreatedAt <= DateTime.SpecifyKind(filter.ToDate.Value, DateTimeKind.Utc));

        query = query.OrderByDescending(o => o.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);

        return new PagedResult<Order>(items, page, size, totalCount);
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
        => await dbContext.Orders.AddAsync(order, cancellationToken);
}