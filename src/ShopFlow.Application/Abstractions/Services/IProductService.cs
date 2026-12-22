using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;

namespace ShopFlow.Application.Abstractions.Services;

public interface IProductService
{
    Task<Result<PagedResult<ProductSummaryDto>>> GetPagedAsync(ProductFilterQuery query, CancellationToken cancellationToken = default);
    Task<Result<ProductDetailDto>> GetBySlugAsync(string slug, bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Result<ProductDetailDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<ProductDetailDto>> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<Result<ProductDetailDto>> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<ProductImageDto>> UploadImageAsync(
        Guid productId,
        Stream fileStream,
        string fileName,
        long fileSize,
        string? altText,
        bool isMain,
        CancellationToken cancellationToken = default);
    Task<Result<ProductImageDto>> AddImageByUrlAsync(
        Guid productId,
        AddProductImageUrlRequest request,
        CancellationToken cancellationToken = default);
    Task<Result> SetMainImageAsync(Guid productId, Guid imageId, CancellationToken cancellationToken = default);
}