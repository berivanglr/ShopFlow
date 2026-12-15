using ShopFlow.Domain.Common;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class ProductImage : BaseEntity
{
    public Guid ProductId { get; private set; }
    public Product Product { get; private set; } = null!;

    public string ImageUrl { get; private set; }
    public string? AltText { get; private set; } // Google Görseller SEO için kritik
    public bool IsMain { get; private set; }
    public int DisplayOrder { get; private set; }

    private ProductImage()
    {
        ImageUrl = null!;
    }

    internal ProductImage(Guid productId, string imageUrl, string? altText, bool isMain, int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
            throw new DomainException("Görsel URL adresi boş olamaz.", "IMAGE_URL_REQUIRED");

        ProductId = productId;
        ImageUrl = imageUrl.Trim();
        AltText = altText?.Trim();
        IsMain = isMain;
        DisplayOrder = displayOrder < 0 ? 0 : displayOrder;
    }

    internal void SetAsMain() => IsMain = true;
    internal void UnsetMain() => IsMain = false;
}