using ShopFlow.Domain.Common;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class Cart : BaseEntity
{
    public Guid? UserId { get; private set; }
    public string? GuestId { get; private set; }

    private readonly List<CartItem> _items = [];
    public IReadOnlyCollection<CartItem> Items => _items.AsReadOnly();

    private Cart() { }

    public static Cart CreateForUser(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Geçerli bir kullanıcı ID belirtilmelidir.", "INVALID_USER_ID");

        return new Cart { UserId = userId };
    }

    public static Cart CreateForGuest(string guestId)
    {
        if (string.IsNullOrWhiteSpace(guestId))
            throw new DomainException("Ziyaretçi kimliği boş olamaz.", "INVALID_GUEST_ID");

        return new Cart { GuestId = guestId.Trim() };
    }

    public void AddItem(Guid productId, int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Sepete eklenecek adet sıfırdan büyük olmalıdır.", "INVALID_QUANTITY");

        var existingItem = _items.FirstOrDefault(x => x.ProductId == productId);
        if (existingItem is not null)
        {
            existingItem.IncreaseQuantity(quantity);
            return;
        }

        _items.Add(new CartItem(Id, productId, quantity));
    }

    public void UpdateItemQuantity(Guid productId, int quantity)
    {
        var item = _items.FirstOrDefault(x => x.ProductId == productId)
            ?? throw new DomainException("Ürün sepette bulunamadı.", "CART_ITEM_NOT_FOUND");

        if (quantity <= 0)
        {
            _items.Remove(item);
            return;
        }

        item.SetQuantity(quantity);
    }

    public void RemoveItem(Guid productId)
    {
        var item = _items.FirstOrDefault(x => x.ProductId == productId);
        if (item is not null)
            _items.Remove(item);
    }

    public void Clear() => _items.Clear();

    public void AssignToUser(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Geçerli bir kullanıcı ID belirtilmelidir.", "INVALID_USER_ID");

        UserId = userId;
        GuestId = null;
    }
}