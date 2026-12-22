using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Helpers;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;
using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Services;

public sealed class ProductService(
    IProductRepository productRepository,
    ICategoryRepository categoryRepository,
    IInventoryRepository inventoryRepository,
    IFileStorageService fileStorageService,
    IUnitOfWork unitOfWork) : IProductService
{
    private static readonly HashSet<string> AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxImageSizeBytes = 5 * 1024 * 1024; // 5 MB

    public async Task<Result<PagedResult<ProductSummaryDto>>> GetPagedAsync(
        ProductFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var pagedProducts = await productRepository.GetPagedAsync(query, cancellationToken);
        var items = pagedProducts.Items.Select(MapToSummary).ToList();

        return Result.Success(new PagedResult<ProductSummaryDto>(
            items,
            pagedProducts.PageNumber,
            pagedProducts.PageSize,
            pagedProducts.TotalCount));
    }

    public async Task<Result<ProductDetailDto>> GetBySlugAsync(
        string slug,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();
        var product = await productRepository.GetBySlugAsync(normalizedSlug, cancellationToken);

        if (product is null || (!includeInactive && !product.IsActive))
            return Result.Failure<ProductDetailDto>(Error.NotFound("PRODUCT_NOT_FOUND", "Ürün bulunamadı."));

        return Result.Success(MapToDetail(product));
    }

    public async Task<Result<ProductDetailDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(id, includeDetails: true, cancellationToken);
        if (product is null)
            return Result.Failure<ProductDetailDto>(Error.NotFound("PRODUCT_NOT_FOUND", "Ürün bulunamadı."));

        return Result.Success(MapToDetail(product));
    }

    public async Task<Result<ProductDetailDto>> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken);
        if (category is null)
            return Result.Failure<ProductDetailDto>(Error.NotFound("CATEGORY_NOT_FOUND", "Seçilen kategori bulunamadı."));

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? SlugHelper.Generate(request.Name)
            : SlugHelper.Generate(request.Slug);

        if (string.IsNullOrWhiteSpace(slug))
            return Result.Failure<ProductDetailDto>(Error.Validation("INVALID_SLUG", "Geçerli bir SEO slug üretilemedi."));

        if (await productRepository.ExistsBySlugAsync(slug, null, cancellationToken))
            return Result.Failure<ProductDetailDto>(Error.Conflict("PRODUCT_SLUG_EXISTS", $"'{slug}' slug değerine sahip bir ürün zaten mevcut."));

        var normalizedSku = request.Sku.Trim().ToUpperInvariant();
        if (await productRepository.ExistsBySkuAsync(normalizedSku, null, cancellationToken))
            return Result.Failure<ProductDetailDto>(Error.Conflict("PRODUCT_SKU_EXISTS", $"'{normalizedSku}' SKU koduna sahip bir ürün zaten mevcut."));

        Guid createdProductId = Guid.Empty;

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var product = new Product(
                request.CategoryId,
                request.Name,
                slug,
                normalizedSku,
                request.Price,
                request.TaxRate,
                request.DiscountPrice,
                request.Description,
                request.MetaTitle,
                request.MetaDescription);

            await productRepository.AddAsync(product, ct);

            var inventory = new Inventory(product.Id, request.InitialStock, request.CriticalThreshold);
            await inventoryRepository.AddAsync(inventory, ct);

            createdProductId = product.Id;
        }, cancellationToken);

        var created = await productRepository.GetByIdAsync(createdProductId, includeDetails: true, cancellationToken);
        return Result.Success(MapToDetail(created!));
    }

    public async Task<Result<ProductDetailDto>> UpdateAsync(
        Guid id,
        UpdateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(id, includeDetails: true, cancellationToken);
        if (product is null)
            return Result.Failure<ProductDetailDto>(Error.NotFound("PRODUCT_NOT_FOUND", "Ürün bulunamadı."));

        if (product.CategoryId != request.CategoryId)
        {
            var category = await categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken);
            if (category is null)
                return Result.Failure<ProductDetailDto>(Error.NotFound("CATEGORY_NOT_FOUND", "Seçilen kategori bulunamadı."));
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? SlugHelper.Generate(request.Name)
            : SlugHelper.Generate(request.Slug);

        if (string.IsNullOrWhiteSpace(slug))
            return Result.Failure<ProductDetailDto>(Error.Validation("INVALID_SLUG", "Geçerli bir SEO slug üretilemedi."));

        if (await productRepository.ExistsBySlugAsync(slug, id, cancellationToken))
            return Result.Failure<ProductDetailDto>(Error.Conflict("PRODUCT_SLUG_EXISTS", $"'{slug}' slug değerine sahip başka bir ürün mevcut."));

        var normalizedSku = request.Sku.Trim().ToUpperInvariant();
        if (await productRepository.ExistsBySkuAsync(normalizedSku, id, cancellationToken))
            return Result.Failure<ProductDetailDto>(Error.Conflict("PRODUCT_SKU_EXISTS", $"'{normalizedSku}' SKU koduna sahip başka bir ürün mevcut."));

        product.ChangeCategory(request.CategoryId);
        product.UpdateDetails(request.Name, slug, normalizedSku, request.Description, request.MetaTitle, request.MetaDescription);
        product.UpdatePricing(request.Price, request.DiscountPrice, request.TaxRate);

        if (request.IsActive) product.Activate();
        else product.Deactivate();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var updated = await productRepository.GetByIdAsync(product.Id, includeDetails: true, cancellationToken);
        return Result.Success(MapToDetail(updated!));
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(id, includeDetails: false, cancellationToken);
        if (product is null)
            return Result.Failure(Error.NotFound("PRODUCT_NOT_FOUND", "Ürün bulunamadı."));

        var inventory = await inventoryRepository.GetByProductIdAsync(id, includeMovements: false, cancellationToken);
        if (inventory is not null)
            inventoryRepository.Remove(inventory);

        productRepository.Remove(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<ProductImageDto>> UploadImageAsync(
        Guid productId,
        Stream fileStream,
        string fileName,
        long fileSize,
        string? altText,
        bool isMain,
        CancellationToken cancellationToken = default)
    {
        if (fileSize <= 0 || fileSize > MaxImageSizeBytes)
            return Result.Failure<ProductImageDto>(Error.Validation("INVALID_FILE_SIZE", "Görsel boyutu 0'dan büyük ve en fazla 5 MB olmalıdır."));

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(extension))
            return Result.Failure<ProductImageDto>(Error.Validation("INVALID_FILE_TYPE", "Yalnızca .jpg, .jpeg, .png ve .webp görselleri yüklenebilir."));

        var product = await productRepository.GetByIdAsync(productId, includeDetails: true, cancellationToken);
        if (product is null)
            return Result.Failure<ProductImageDto>(Error.NotFound("PRODUCT_NOT_FOUND", "Ürün bulunamadı."));

        var imageUrl = await fileStorageService.UploadAsync(fileStream, fileName, "products", cancellationToken);
        var image = product.AddImage(imageUrl, altText, isMain, product.Images.Count);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new ProductImageDto(image.Id, image.ImageUrl, image.AltText, image.IsMain, image.DisplayOrder));
    }

    public async Task<Result<ProductImageDto>> AddImageByUrlAsync(
        Guid productId,
        AddProductImageUrlRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(productId, includeDetails: true, cancellationToken);
        if (product is null)
            return Result.Failure<ProductImageDto>(Error.NotFound("PRODUCT_NOT_FOUND", "Ürün bulunamadı."));

        var image = product.AddImage(request.ImageUrl, request.AltText, request.IsMain, product.Images.Count);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new ProductImageDto(image.Id, image.ImageUrl, image.AltText, image.IsMain, image.DisplayOrder));
    }

    public async Task<Result> SetMainImageAsync(Guid productId, Guid imageId, CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(productId, includeDetails: true, cancellationToken);
        if (product is null)
            return Result.Failure(Error.NotFound("PRODUCT_NOT_FOUND", "Ürün bulunamadı."));

        product.SetMainImage(imageId);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static ProductSummaryDto MapToSummary(Product product)
    {
        var mainImage = product.Images.FirstOrDefault(i => i.IsMain)
            ?? product.Images.OrderBy(i => i.DisplayOrder).FirstOrDefault();

        return new ProductSummaryDto(
            product.Id,
            product.Name,
            product.Slug,
            product.Sku,
            product.Category.Name,
            product.Category.Slug,
            product.Price,
            product.DiscountPrice,
            product.GetEffectivePrice(),
            product.Inventory?.AvailableQuantity ?? 0,
            product.IsActive,
            mainImage?.ImageUrl);
    }

    private static ProductDetailDto MapToDetail(Product product)
    {
        var images = product.Images
            .OrderByDescending(i => i.IsMain)
            .ThenBy(i => i.DisplayOrder)
            .Select(i => new ProductImageDto(i.Id, i.ImageUrl, i.AltText, i.IsMain, i.DisplayOrder))
            .ToList();

        return new ProductDetailDto(
            product.Id,
            product.CategoryId,
            product.Category.Name,
            product.Category.Slug,
            product.Name,
            product.Slug,
            product.Sku,
            product.Description,
            product.MetaTitle,
            product.MetaDescription,
            product.Price,
            product.DiscountPrice,
            product.GetEffectivePrice(),
            product.TaxRate,
            product.Inventory?.AvailableQuantity ?? 0,
            product.Inventory?.IsLowStock() ?? true,
            product.IsActive,
            images);
    }
}