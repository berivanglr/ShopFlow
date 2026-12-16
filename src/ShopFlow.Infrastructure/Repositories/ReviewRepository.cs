using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Common.Models;
using ShopFlow.Domain.Entities;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Repositories;

public sealed class ReviewRepository(ShopFlowDbContext dbContext) : IReviewRepository
{
    public Task<Review?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Reviews.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Review?> GetByProductAndUserAsync(Guid productId, Guid userId, CancellationToken cancellationToken = default)
        => dbContext.Reviews.FirstOrDefaultAsync(r => r.ProductId == productId && r.UserId == userId, cancellationToken);

    public async Task<PagedResult<Review>> GetApprovedByProductAsync(
        Guid productId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 50);

        var query = dbContext.Reviews
            .AsNoTracking()
            .Where(r => r.ProductId == productId && r.IsApproved)
            .OrderByDescending(r => r.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);

        return new PagedResult<Review>(items, page, size, totalCount);
    }

    public async Task<PagedResult<Review>> GetPendingAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, pageNumber);
        var size = Math.Clamp(pageSize, 1, 50);

        var query = dbContext.Reviews
            .AsNoTracking()
            .Where(r => !r.IsApproved)
            .OrderBy(r => r.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);

        return new PagedResult<Review>(items, page, size, totalCount);
    }

    public async Task<IReadOnlyList<Review>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default)
        => await dbContext.Reviews
            .AsNoTracking()
            .Include(r => r.Product)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<(double AverageRating, int ReviewCount)> GetRatingSummaryAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var stats = await dbContext.Reviews
            .AsNoTracking()
            .Where(r => r.ProductId == productId && r.IsApproved)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Average = g.Average(r => (double)r.Rating),
                Count = g.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return stats is null ? (0d, 0) : (stats.Average, stats.Count);
    }

    public async Task AddAsync(Review review, CancellationToken cancellationToken = default)
        => await dbContext.Reviews.AddAsync(review, cancellationToken);

    public void Remove(Review review)
        => dbContext.Reviews.Remove(review);
}