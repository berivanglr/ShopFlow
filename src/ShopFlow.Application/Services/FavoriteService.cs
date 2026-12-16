using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;
using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Services;

public sealed class FavoriteService(
    IFavoriteRepository favoriteRepository,
    IProductRepository productRepository,
    IUnitOfWork unitOfWork) : IFavoriteService
{
    public async Task<Result<IReadOnlyList<ProductSummaryDto>>> GetMyFavoritesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var favorites = await favoriteRepository.GetByUserWithProductsAsync(userId, cancellationToken);

        var items = favorites
            .Where(f => f.Product is not null && f.Product.IsActive)
            .Select(f =>
            {
                var p = f.Product;
                var mainImage = p.Images.FirstOrDefault(i => i.IsMain)?.ImageUrl
                    ?? p.Images.OrderBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl;

                return new ProductSummaryDto(
                    p.Id,
                    p.Name,
                    p.Slug,
                    p.Sku,
                    p.Category.Name,
                    p.Category.Slug,
                    p.Price,
                    p.DiscountPrice,
                    p.GetEffectivePrice(),
                    p.Inventory?.AvailableQuantity ?? 0,
                    p.IsActive,
                    mainImage);
            })
            .ToList();

        return Result.Success<IReadOnlyList<ProductSummaryDto>>(items);
    }

    public async Task<Result<IReadOnlyList<Guid>>> GetMyFavoriteIdsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var ids = await favoriteRepository.GetProductIdsByUserAsync(userId, cancellationToken);
        return Result.Success(ids);
    }

    public async Task<Result<ToggleFavoriteResponse>> ToggleAsync(
        Guid userId,
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var existing = await favoriteRepository.GetByUserAndProductAsync(userId, productId, cancellationToken);
        if (existing is not null)
        {
            favoriteRepository.Remove(existing);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Success(new ToggleFavoriteResponse(productId, false));
        }

        var product = await productRepository.GetByIdAsync(productId, includeDetails: false, cancellationToken);
        if (product is null || !product.IsActive)
            return Result.Failure<ToggleFavoriteResponse>(Error.NotFound("PRODUCT_NOT_FOUND", "Ürün bulunamadı."));

        var favorite = new Favorite(userId, productId);
        await favoriteRepository.AddAsync(favorite, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new ToggleFavoriteResponse(productId, true));
    }
}