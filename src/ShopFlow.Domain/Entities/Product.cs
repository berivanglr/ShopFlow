using System.Diagnostics.CodeAnalysis;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class Product : BaseEntity
{
    public Guid CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;

    public string Name { get; private set; }
    public string Slug { get; private set; }
    public string Sku { get; private set; }
    public string? Description { get; private set; }

    // Google SEO Alanları
    public string? MetaTitle { get; private set; }
    public string? MetaDescription { get; private set; }

    // Fiyatlandırma
    public decimal Price { get; private set; }
    public decimal? DiscountPrice { get; private set; }
    public decimal TaxRate { get; private set; } // Örn: 20 (%20 KDV)
    public bool IsActive { get; private set; }

    // 1-1 Stok İlişkisi
    public Inventory? Inventory { get; private set; }

    private readonly List<ProductImage> _images = [];
    public IReadOnlyCollection<ProductImage> Images => _images.AsReadOnly();

    private Product()
    {
        Name = null!;
        Slug = null!;
        Sku = null!;
    }

    public Product(
        Guid categoryId,
        string name,
        string slug,
        string sku,
        decimal price,
        decimal taxRate = 20m,
        decimal? discountPrice = null,
        string? description = null,
        string? metaTitle = null,
        string? metaDescription = null)
    {
        ChangeCategory(categoryId);
        UpdateDetails(name, slug, sku, description, metaTitle, metaDescription);
        UpdatePricing(price, discountPrice, taxRate);
        IsActive = true;
    }

    // Ürünün geçerli satış fiyatını hesaplayan domain metodu (Single Source of Truth)
    public decimal GetEffectivePrice() => DiscountPrice ?? Price;

    [MemberNotNull(nameof(Name), nameof(Slug), nameof(Sku))]
    public void UpdateDetails(
        string name,
        string slug,
        string sku,
        string? description,
        string? metaTitle = null,
        string? metaDescription = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Ürün adı boş olamaz.", "PRODUCT_NAME_REQUIRED");

        if (string.IsNullOrWhiteSpace(slug))
            throw new DomainException("Ürün SEO slug değeri boş olamaz.", "PRODUCT_SLUG_REQUIRED");

        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("Ürün SKU (Stok Kodu) boş olamaz.", "PRODUCT_SKU_REQUIRED");

        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        Sku = sku.Trim().ToUpperInvariant();
        Description = description?.Trim();
        MetaTitle = string.IsNullOrWhiteSpace(metaTitle) ? Name : metaTitle.Trim();
        MetaDescription = metaDescription?.Trim();
    }

    public void UpdatePricing(decimal price, decimal? discountPrice, decimal taxRate)
    {
        if (price <= 0)
            throw new DomainException("Ürün fiyatı sıfırdan büyük olmalıdır.", "INVALID_PRODUCT_PRICE");

        if (discountPrice.HasValue && (discountPrice.Value <= 0 || discountPrice.Value >= price))
            throw new DomainException("İndirimli fiyat sıfırdan büyük ve normal fiyattan küçük olmalıdır.", "INVALID_DISCOUNT_PRICE");

        if (taxRate < 0 || taxRate > 100)
            throw new DomainException("KDV oranı 0 ile 100 arasında olmalıdır.", "INVALID_TAX_RATE");

        Price = price;
        DiscountPrice = discountPrice;
        TaxRate = taxRate;
    }

    public void ChangeCategory(Guid categoryId)
    {
        if (categoryId == Guid.Empty)
            throw new DomainException("Geçerli bir kategori seçilmelidir.", "INVALID_CATEGORY_ID");

        CategoryId = categoryId;
    }

    public ProductImage AddImage(string imageUrl, string? altText = null, bool isMain = false, int displayOrder = 0)
    {
        if (_images.Count == 0)
            isMain = true;

        if (isMain)
        {
            foreach (var existing in _images)
                existing.UnsetMain();
        }

        var image = new ProductImage(Id, imageUrl, altText ?? Name, isMain, displayOrder);
        _images.Add(image);
        return image;
    }

    public void SetMainImage(Guid imageId)
    {
        var target = _images.FirstOrDefault(x => x.Id == imageId)
            ?? throw new DomainException("Görsel bu ürüne ait değil.", "IMAGE_NOT_FOUND");

        foreach (var img in _images)
            img.UnsetMain();

        target.SetAsMain();
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}