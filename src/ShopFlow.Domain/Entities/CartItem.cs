using ShopFlow.Domain.Common;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class CartItem : BaseEntity
{
    public Guid CartId { get; private set; }
    public Cart Cart { get; private set; } = null!;

    public Guid ProductId { get; private set; }
    public Product Product { get; private set; } = null!;

    public int Quantity { get; private set; }

    private CartItem() { }

    internal CartItem(Guid cartId, Guid productId, int quantity)
    {
        if (productId == Guid.Empty)
            throw new DomainException("Geçerli bir ürün seçilmelidir.", "INVALID_PRODUCT_ID");

        CartId = cartId;
        ProductId = productId;
        SetQuantity(quantity);
    }

    internal void IncreaseQuantity(int amount)
    {
        if (amount <= 0)
            throw new DomainException("Artırılacak adet sıfırdan büyük olmalıdır.", "INVALID_QUANTITY");

        Quantity += amount;
    }

    internal void SetQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Ürün adedi en az 1 olmalıdır.", "INVALID_QUANTITY");

        Quantity = quantity;
    }
}