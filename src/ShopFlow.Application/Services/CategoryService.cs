using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Helpers;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;
using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Services;

public sealed class CategoryService(
    ICategoryRepository categoryRepository,
    ICacheService cacheService,
    IUnitOfWork unitOfWork) : ICategoryService
{
    private const string CategoryTreeCacheKey = "categories:tree";

    public async Task<Result<IReadOnlyList<CategoryTreeDto>>> GetTreeAsync(CancellationToken cancellationToken = default)
    {
        var roots = await cacheService.GetOrCreateAsync(
            CategoryTreeCacheKey,
            async ct =>
            {
                var categories = await categoryRepository.GetAllAsync(ct);

                var childrenMap = categories
                    .Where(c => c.ParentCategoryId.HasValue)
                    .GroupBy(c => c.ParentCategoryId!.Value)
                    .ToDictionary(g => g.Key, g => g.OrderBy(c => c.Name).ToList());

                List<CategoryTreeDto> BuildChildren(Guid parentId)
                {
                    if (!childrenMap.TryGetValue(parentId, out var children))
                        return [];

                    return children
                        .Select(c => new CategoryTreeDto(c.Id, c.Name, c.Slug, c.Description, BuildChildren(c.Id)))
                        .ToList();
                }

                return (IReadOnlyList<CategoryTreeDto>)categories
                    .Where(c => c.ParentCategoryId is null)
                    .OrderBy(c => c.Name)
                    .Select(c => new CategoryTreeDto(c.Id, c.Name, c.Slug, c.Description, BuildChildren(c.Id)))
                    .ToList();
            },
            TimeSpan.FromMinutes(15),
            cancellationToken);

        return Result.Success(roots);
    }

    public async Task<Result<IReadOnlyList<CategoryDto>>> GetAllFlatAsync(CancellationToken cancellationToken = default)
    {
        var categories = await categoryRepository.GetAllAsync(cancellationToken);
        var dtos = categories
            .OrderBy(c => c.Name)
            .Select(MapToDto)
            .ToList();

        return Result.Success<IReadOnlyList<CategoryDto>>(dtos);
    }

    public async Task<Result<CategoryDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var category = await categoryRepository.GetBySlugAsync(slug.Trim().ToLowerInvariant(), cancellationToken);
        if (category is null)
            return Result.Failure<CategoryDto>(Error.NotFound("CATEGORY_NOT_FOUND", "Kategori bulunamadı."));

        return Result.Success(MapToDto(category));
    }

    public async Task<Result<CategoryDto>> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? SlugHelper.Generate(request.Name)
            : SlugHelper.Generate(request.Slug);

        if (string.IsNullOrWhiteSpace(slug))
            return Result.Failure<CategoryDto>(Error.Validation("INVALID_SLUG", "Geçerli bir SEO slug üretilemedi."));

        if (await categoryRepository.ExistsBySlugAsync(slug, null, cancellationToken))
            return Result.Failure<CategoryDto>(Error.Conflict("CATEGORY_SLUG_EXISTS", $"'{slug}' slug değerine sahip bir kategori zaten mevcut."));

        if (request.ParentCategoryId.HasValue)
        {
            var parent = await categoryRepository.GetByIdAsync(request.ParentCategoryId.Value, cancellationToken);
            if (parent is null)
                return Result.Failure<CategoryDto>(Error.NotFound("PARENT_CATEGORY_NOT_FOUND", "Seçilen üst kategori bulunamadı."));
        }

        var category = new Category(request.Name, slug, request.Description, request.ParentCategoryId);
        await categoryRepository.AddAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CategoryTreeCacheKey, cancellationToken);

        return Result.Success(MapToDto(category));
    }

    public async Task<Result<CategoryDto>> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
            return Result.Failure<CategoryDto>(Error.NotFound("CATEGORY_NOT_FOUND", "Kategori bulunamadı."));

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? SlugHelper.Generate(request.Name)
            : SlugHelper.Generate(request.Slug);

        if (string.IsNullOrWhiteSpace(slug))
            return Result.Failure<CategoryDto>(Error.Validation("INVALID_SLUG", "Geçerli bir SEO slug üretilemedi."));

        if (await categoryRepository.ExistsBySlugAsync(slug, id, cancellationToken))
            return Result.Failure<CategoryDto>(Error.Conflict("CATEGORY_SLUG_EXISTS", $"'{slug}' slug değerine sahip başka bir kategori zaten mevcut."));

        if (request.ParentCategoryId.HasValue)
        {
            if (request.ParentCategoryId.Value == id)
                return Result.Failure<CategoryDto>(Error.Validation("CATEGORY_SELF_PARENT", "Bir kategori kendi üst kategorisi olamaz."));

            var parent = await categoryRepository.GetByIdAsync(request.ParentCategoryId.Value, cancellationToken);
            if (parent is null)
                return Result.Failure<CategoryDto>(Error.NotFound("PARENT_CATEGORY_NOT_FOUND", "Seçilen üst kategori bulunamadı."));
        }

        category.UpdateDetails(request.Name, slug, request.Description, request.ParentCategoryId);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CategoryTreeCacheKey, cancellationToken);

        return Result.Success(MapToDto(category));
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
            return Result.Failure(Error.NotFound("CATEGORY_NOT_FOUND", "Kategori bulunamadı."));

        if (await categoryRepository.HasChildrenOrProductsAsync(id, cancellationToken))
            return Result.Failure(Error.Conflict("CATEGORY_IN_USE", "Alt kategorisi veya ürünü bulunan bir kategori silinemez."));

        categoryRepository.Remove(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(CategoryTreeCacheKey, cancellationToken);

        return Result.Success();
    }

    private static CategoryDto MapToDto(Category category)
        => new(category.Id, category.Name, category.Slug, category.Description, category.ParentCategoryId);
}