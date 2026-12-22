namespace ShopFlow.Application.DTOs.Catalog;

public sealed record ProductFilterQuery(
    string? Search = null,
    string? CategorySlug = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    bool InStockOnly = false,
    bool IncludeInactive = false,
    string SortBy = "newest",
    int PageNumber = 1,
    int PageSize = 12);

public sealed record CreateProductRequest(
    Guid CategoryId,
    string Name,
    string? Slug,
    string Sku,
    decimal Price,
    decimal? DiscountPrice = null,
    decimal TaxRate = 20m,
    string? Description = null,
    string? MetaTitle = null,
    string? MetaDescription = null,
    int InitialStock = 0,
    int CriticalThreshold = 5);

public sealed record UpdateProductRequest(
    Guid CategoryId,
    string Name,
    string? Slug,
    string Sku,
    decimal Price,
    decimal? DiscountPrice,
    decimal TaxRate,
    string? Description,
    string? MetaTitle,
    string? MetaDescription,
    bool IsActive);

public sealed record AddProductImageUrlRequest(
    string ImageUrl,
    string? AltText = null,
    bool IsMain = false);

public sealed record ProductImageDto(
    Guid Id,
    string ImageUrl,
    string? AltText,
    bool IsMain,
    int DisplayOrder);

public sealed record ProductSummaryDto(
    Guid Id,
    string Name,
    string Slug,
    string Sku,
    string CategoryName,
    string CategorySlug,
    decimal Price,
    decimal? DiscountPrice,
    decimal EffectivePrice,
    int AvailableStock,
    bool IsActive,
    string? MainImageUrl);

public sealed record ProductDetailDto(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string CategorySlug,
    string Name,
    string Slug,
    string Sku,
    string? Description,
    string? MetaTitle,
    string? MetaDescription,
    decimal Price,
    decimal? DiscountPrice,
    decimal EffectivePrice,
    decimal TaxRate,
    int AvailableStock,
    bool IsLowStock,
    bool IsActive,
    IReadOnlyList<ProductImageDto> Images);