using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;

namespace ShopFlow.Application.Abstractions.Services;

public interface ICategoryService
{
    Task<Result<IReadOnlyList<CategoryTreeDto>>> GetTreeAsync(CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<CategoryDto>>> GetAllFlatAsync(CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}