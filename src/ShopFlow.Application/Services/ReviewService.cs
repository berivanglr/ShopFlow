using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;
using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Services;

public sealed class ReviewService(
    IReviewRepository reviewRepository,
    IProductRepository productRepository,
    IUserLookupService userLookupService,
    IUnitOfWork unitOfWork) : IReviewService
{
    public async Task<Result<ProductReviewsSummaryDto>> GetProductReviewsAsync(
        Guid productId,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var (avgRating, totalCount) = await reviewRepository.GetRatingSummaryAsync(productId, cancellationToken);
        var paged = await reviewRepository.GetApprovedByProductAsync(productId, pageNumber, pageSize, cancellationToken);
        var nameMap = await userLookupService.GetDisplayNamesAsync(paged.Items.Select(r => r.UserId), cancellationToken);

        var items = paged.Items.Select(r => MapToDto(r, nameMap)).ToList();

        return Result.Success(new ProductReviewsSummaryDto(
            Math.Round(avgRating, 2),
            totalCount,
            new PagedResult<ReviewDto>(items, paged.PageNumber, paged.PageSize, paged.TotalCount)));
    }

    public async Task<Result<PagedResult<ReviewDto>>> GetPendingReviewsAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var paged = await reviewRepository.GetPendingAsync(pageNumber, pageSize, cancellationToken);
        var nameMap = await userLookupService.GetDisplayNamesAsync(paged.Items.Select(r => r.UserId), cancellationToken);

        var items = paged.Items.Select(r => MapToDto(r, nameMap)).ToList();

        return Result.Success(new PagedResult<ReviewDto>(items, paged.PageNumber, paged.PageSize, paged.TotalCount));
    }

    public async Task<Result<IReadOnlyList<MyReviewDto>>> GetMyReviewsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var reviews = await reviewRepository.GetByUserAsync(userId, cancellationToken);

        var items = reviews
            .Select(r => new MyReviewDto(
                r.Id,
                r.ProductId,
                r.Product?.Name ?? "Ürün",
                r.Product?.Slug,
                r.Rating,
                r.Comment,
                r.IsApproved,
                r.CreatedAt))
            .ToList();

        return Result.Success<IReadOnlyList<MyReviewDto>>(items);
    }

    public async Task<Result<ReviewDto>> CreateAsync(
        Guid productId,
        Guid userId,
        CreateReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(productId, includeDetails: false, cancellationToken);
        if (product is null || !product.IsActive)
            return Result.Failure<ReviewDto>(Error.NotFound("PRODUCT_NOT_FOUND", "Ürün bulunamadı."));

        var existing = await reviewRepository.GetByProductAndUserAsync(productId, userId, cancellationToken);
        if (existing is not null)
            return Result.Failure<ReviewDto>(Error.Conflict("REVIEW_ALREADY_EXISTS", "Bu ürüne zaten bir yorum eklediniz."));

        var review = new Review(productId, userId, request.Rating, request.Comment);
        await reviewRepository.AddAsync(review, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var nameMap = await userLookupService.GetDisplayNamesAsync([userId], cancellationToken);
        return Result.Success(MapToDto(review, nameMap));
    }

    public async Task<Result<ReviewDto>> ApproveAsync(Guid reviewId, CancellationToken cancellationToken = default)
    {
        var review = await reviewRepository.GetByIdAsync(reviewId, cancellationToken);
        if (review is null)
            return Result.Failure<ReviewDto>(Error.NotFound("REVIEW_NOT_FOUND", "Yorum bulunamadı."));

        review.Approve();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var nameMap = await userLookupService.GetDisplayNamesAsync([review.UserId], cancellationToken);
        return Result.Success(MapToDto(review, nameMap));
    }

    public async Task<Result> DeleteAsync(
        Guid reviewId,
        Guid requesterUserId,
        bool isAdminOrManager,
        CancellationToken cancellationToken = default)
    {
        var review = await reviewRepository.GetByIdAsync(reviewId, cancellationToken);
        if (review is null)
            return Result.Failure(Error.NotFound("REVIEW_NOT_FOUND", "Yorum bulunamadı."));

        if (!isAdminOrManager && review.UserId != requesterUserId)
            return Result.Failure(Error.Forbidden("REVIEW_ACCESS_DENIED", "Bu yorumu silme yetkiniz yok."));

        reviewRepository.Remove(review);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static ReviewDto MapToDto(Review review, IReadOnlyDictionary<Guid, string> nameMap)
    {
        var authorName = nameMap.TryGetValue(review.UserId, out var fullName) && !string.IsNullOrWhiteSpace(fullName)
            ? fullName
            : "ShopFlow Müşterisi";

        return new ReviewDto(
            review.Id,
            review.ProductId,
            review.UserId,
            authorName,
            review.Rating,
            review.Comment,
            review.IsApproved,
            review.CreatedAt);
    }
}