namespace ShopFlow.Application.DTOs.Catalog;

public sealed record CreateCategoryRequest(
    string Name,
    string? Slug,
    string? Description,
    Guid? ParentCategoryId);

public sealed record UpdateCategoryRequest(
    string Name,
    string? Slug,
    string? Description,
    Guid? ParentCategoryId);

public sealed record CategoryDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    Guid? ParentCategoryId);

public sealed record CategoryTreeDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    IReadOnlyList<CategoryTreeDto> Children);