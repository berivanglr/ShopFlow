using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;

namespace ShopFlow.Application.Abstractions.Services;

public interface IFavoriteService
{
    Task<Result<IReadOnlyList<ProductSummaryDto>>> GetMyFavoritesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<Guid>>> GetMyFavoriteIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result<ToggleFavoriteResponse>> ToggleAsync(Guid userId, Guid productId, CancellationToken cancellationToken = default);
}