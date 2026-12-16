using ShopFlow.Domain.Common;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class Favorite : BaseEntity
{
    public Guid UserId { get; private set; }
    public Guid ProductId { get; private set; }
    public Product Product { get; private set; } = null!;

    private Favorite() { }

    public Favorite(Guid userId, Guid productId)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Geçerli bir kullanıcı ID belirtilmelidir.", "INVALID_USER_ID");

        if (productId == Guid.Empty)
            throw new DomainException("Geçerli bir ürün ID belirtilmelidir.", "INVALID_PRODUCT_ID");

        UserId = userId;
        ProductId = productId;
    }
}