using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;

namespace ShopFlow.Application.Abstractions.Services;

public interface IReviewService
{
    Task<Result<ProductReviewsSummaryDto>> GetProductReviewsAsync(Guid productId, int pageNumber = 1, int pageSize = 10, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<ReviewDto>>> GetPendingReviewsAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<MyReviewDto>>> GetMyReviewsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result<ReviewDto>> CreateAsync(Guid productId, Guid userId, CreateReviewRequest request, CancellationToken cancellationToken = default);
    Task<Result<ReviewDto>> ApproveAsync(Guid reviewId, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid reviewId, Guid requesterUserId, bool isAdminOrManager, CancellationToken cancellationToken = default);
}