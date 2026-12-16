using ShopFlow.Application.Common.Models;
using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Abstractions.Persistence;

public interface IReviewRepository
{
    Task<Review?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Review?> GetByProductAndUserAsync(Guid productId, Guid userId, CancellationToken cancellationToken = default);
    Task<PagedResult<Review>> GetApprovedByProductAsync(Guid productId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<Review>> GetPendingAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Review>> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<(double AverageRating, int ReviewCount)> GetRatingSummaryAsync(Guid productId, CancellationToken cancellationToken = default);
    Task AddAsync(Review review, CancellationToken cancellationToken = default);
    void Remove(Review review);
}