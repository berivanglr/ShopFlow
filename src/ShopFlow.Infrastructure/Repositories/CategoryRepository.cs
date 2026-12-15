using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Domain.Entities;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Repositories;

public sealed class CategoryRepository(ShopFlowDbContext dbContext) : ICategoryRepository
{
    public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
        => dbContext.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Slug == slug, cancellationToken);

    public Task<bool> ExistsBySlugAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default)
        => dbContext.Categories.AnyAsync(
            c => c.Slug == slug && (!excludeId.HasValue || c.Id != excludeId.Value),
            cancellationToken);

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default)
        => await dbContext.Categories.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<bool> HasChildrenOrProductsAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        var hasChildren = await dbContext.Categories.AnyAsync(c => c.ParentCategoryId == categoryId, cancellationToken);
        if (hasChildren) return true;

        return await dbContext.Products.AnyAsync(p => p.CategoryId == categoryId, cancellationToken);
    }

    public async Task AddAsync(Category category, CancellationToken cancellationToken = default)
        => await dbContext.Categories.AddAsync(category, cancellationToken);

    public void Remove(Category category)
        => dbContext.Categories.Remove(category);
}