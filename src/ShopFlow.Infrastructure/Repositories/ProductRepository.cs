using Microsoft.EntityFrameworkCore;
using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;
using ShopFlow.Domain.Entities;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Repositories;

public sealed class ProductRepository(ShopFlowDbContext dbContext) : IProductRepository
{
    public async Task<Product?> GetByIdAsync(
        Guid id,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Product> query = dbContext.Products;

        if (includeDetails)
        {
            query = query
                .Include(p => p.Category)
                .Include(p => p.Inventory)
                .Include(p => p.Images);
        }

        return await query.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public Task<Product?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
        => dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Inventory)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken);

    public Task<bool> ExistsBySlugAsync(string slug, Guid? excludeId = null, CancellationToken cancellationToken = default)
        => dbContext.Products.AnyAsync(
            p => p.Slug == slug && (!excludeId.HasValue || p.Id != excludeId.Value),
            cancellationToken);

    public Task<bool> ExistsBySkuAsync(string sku, Guid? excludeId = null, CancellationToken cancellationToken = default)
        => dbContext.Products.AnyAsync(
            p => p.Sku == sku && (!excludeId.HasValue || p.Id != excludeId.Value),
            cancellationToken);

    public async Task<PagedResult<Product>> GetPagedAsync(
        ProductFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        IQueryable<Product> productsQuery = dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Inventory)
            .Include(p => p.Images);

        if (!query.IncludeInactive)
        {
            productsQuery = productsQuery.Where(p => p.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(query.CategorySlug))
        {
            var catSlug = query.CategorySlug.Trim().ToLowerInvariant();
            productsQuery = productsQuery.Where(p =>
                p.Category.Slug == catSlug ||
                (p.Category.ParentCategory != null && p.Category.ParentCategory.Slug == catSlug));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            productsQuery = productsQuery.Where(p =>
                p.Name.ToLower().Contains(search) ||
                p.Sku.ToLower().Contains(search) ||
                (p.Description != null && p.Description.ToLower().Contains(search)));
        }

        if (query.MinPrice.HasValue)
        {
            productsQuery = productsQuery.Where(p => (p.DiscountPrice ?? p.Price) >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            productsQuery = productsQuery.Where(p => (p.DiscountPrice ?? p.Price) <= query.MaxPrice.Value);
        }

        if (query.InStockOnly)
        {
            productsQuery = productsQuery.Where(p =>
                p.Inventory != null && (p.Inventory.QuantityOnHand - p.Inventory.ReservedQuantity) > 0);
        }

        productsQuery = query.SortBy.Trim().ToLowerInvariant() switch
        {
            "price_asc" => productsQuery.OrderBy(p => p.DiscountPrice ?? p.Price),
            "price_desc" => productsQuery.OrderByDescending(p => p.DiscountPrice ?? p.Price),
            "name_asc" => productsQuery.OrderBy(p => p.Name),
            _ => productsQuery.OrderByDescending(p => p.CreatedAt)
        };

        var totalCount = await productsQuery.CountAsync(cancellationToken);

        var items = await productsQuery
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Product>(items, pageNumber, pageSize, totalCount);
    }

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
        => await dbContext.Products.AddAsync(product, cancellationToken);

    public void Remove(Product product)
        => dbContext.Products.Remove(product);
}