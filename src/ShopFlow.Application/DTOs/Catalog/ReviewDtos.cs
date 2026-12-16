using ShopFlow.Application.Common.Models;

namespace ShopFlow.Application.DTOs.Catalog;

public sealed record CreateReviewRequest(int Rating, string Comment);

public sealed record ReviewDto(
    Guid Id,
    Guid ProductId,
    Guid UserId,
    string AuthorName,
    int Rating,
    string Comment,
    bool IsApproved,
    DateTime CreatedAt);

public sealed record MyReviewDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string? ProductSlug,
    int Rating,
    string Comment,
    bool IsApproved,
    DateTime CreatedAt);

public sealed record ProductReviewsSummaryDto(
    double AverageRating,
    int TotalReviews,
    PagedResult<ReviewDto> Reviews);