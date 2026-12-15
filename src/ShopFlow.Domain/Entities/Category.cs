using System.Diagnostics.CodeAnalysis;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class Category : BaseEntity
{
    public string Name { get; private set; }
    public string Slug { get; private set; }
    public string? Description { get; private set; }

    // Self-Referencing (Kendi Kendine İlişki - Alt Kategoriler)
    public Guid? ParentCategoryId { get; private set; }
    public Category? ParentCategory { get; private set; }

    private readonly List<Category> _subCategories = [];
    public IReadOnlyCollection<Category> SubCategories => _subCategories.AsReadOnly();

    private readonly List<Product> _products = [];
    public IReadOnlyCollection<Product> Products => _products.AsReadOnly();

    // EF Core için
    private Category()
    {
        Name = null!;
        Slug = null!;
    }

    public Category(string name, string slug, string? description = null, Guid? parentCategoryId = null)
    {
        UpdateDetails(name, slug, description, parentCategoryId);
    }

    [MemberNotNull(nameof(Name), nameof(Slug))]
    public void UpdateDetails(string name, string slug, string? description, Guid? parentCategoryId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Kategori adı boş olamaz.", "CATEGORY_NAME_REQUIRED");

        if (string.IsNullOrWhiteSpace(slug))
            throw new DomainException("Kategori SEO slug değeri boş olamaz.", "CATEGORY_SLUG_REQUIRED");

        if (parentCategoryId.HasValue && parentCategoryId.Value == Id)
            throw new DomainException("Bir kategori kendi üst kategorisi olamaz.", "CATEGORY_SELF_PARENT");

        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        Description = description?.Trim();
        ParentCategoryId = parentCategoryId;
    }
}