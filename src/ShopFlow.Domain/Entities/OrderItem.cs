using ShopFlow.Domain.Common;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class OrderItem : BaseEntity
{
    public Guid OrderId { get; private set; }
    public Order Order { get; private set; } = null!;

    public Guid ProductId { get; private set; }
    public Product Product { get; private set; } = null!;

    // Snapshot Alanları (Ürün değişse bile sipariş kaydı bozulmaz)
    public string ProductName { get; private set; }
    public string ProductSku { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TaxRate { get; private set; }
    public int Quantity { get; private set; }

    public decimal LineTotal => UnitPrice * Quantity;

    private OrderItem()
    {
        ProductName = null!;
        ProductSku = null!;
    }

    internal OrderItem(
        Guid orderId,
        Guid productId,
        string productName,
        string productSku,
        decimal unitPrice,
        decimal taxRate,
        int quantity)
    {
        if (productId == Guid.Empty)
            throw new DomainException("Geçerli bir ürün seçilmelidir.", "INVALID_PRODUCT_ID");

        if (string.IsNullOrWhiteSpace(productName))
            throw new DomainException("Sipariş kalemi ürün adı boş olamaz.", "ORDER_ITEM_NAME_REQUIRED");

        if (unitPrice <= 0)
            throw new DomainException("Birim fiyat sıfırdan büyük olmalıdır.", "INVALID_UNIT_PRICE");

        if (quantity <= 0)
            throw new DomainException("Sipariş adedi en az 1 olmalıdır.", "INVALID_QUANTITY");

        OrderId = orderId;
        ProductId = productId;
        ProductName = productName.Trim();
        ProductSku = productSku.Trim().ToUpperInvariant();
        UnitPrice = unitPrice;
        TaxRate = taxRate;
        Quantity = quantity;
    }
}