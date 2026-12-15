using ShopFlow.Domain.Common;
using ShopFlow.Domain.Enums;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class Order : BaseEntity
{
    public string OrderNumber { get; private set; }
    public Guid UserId { get; private set; }
    public OrderStatus Status { get; private set; }

    public decimal SubTotal { get; private set; }
    public decimal DiscountTotal { get; private set; }
    public decimal ShippingCost { get; private set; }
    public decimal GrandTotal { get; private set; }

    public Guid? CouponId { get; private set; }
    public Coupon? Coupon { get; private set; }

    // Value Object Snapshot
    public ShippingAddress ShippingAddress { get; private set; }

    public string? CargoCompany { get; private set; }
    public string? TrackingNumber { get; private set; }
    public string? CancellationReason { get; private set; }

    private readonly List<OrderItem> _items = [];
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    private readonly List<Payment> _payments = [];
    public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

    private Order()
    {
        OrderNumber = null!;
        ShippingAddress = null!;
    }

    public Order(Guid userId, string orderNumber, ShippingAddress shippingAddress, decimal shippingCost = 0m)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Geçerli bir kullanıcı ID belirtilmelidir.", "INVALID_USER_ID");

        if (string.IsNullOrWhiteSpace(orderNumber))
            throw new DomainException("Sipariş numarası boş olamaz.", "ORDER_NUMBER_REQUIRED");

        if (shippingCost < 0)
            throw new DomainException("Kargo ücreti negatif olamaz.", "INVALID_SHIPPING_COST");

        UserId = userId;
        OrderNumber = orderNumber.Trim().ToUpperInvariant();
        ShippingAddress = shippingAddress ?? throw new DomainException("Teslimat adresi zorunludur.", "SHIPPING_ADDRESS_REQUIRED");
        ShippingCost = shippingCost;
        Status = OrderStatus.Pending;
        RecalculateTotals();
    }

    public void AddItem(Guid productId, string productName, string productSku, decimal unitPrice, decimal taxRate, int quantity)
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Sadece bekleyen siparişlere ürün eklenebilir.", "ORDER_NOT_MODIFIABLE");

        var item = new OrderItem(Id, productId, productName, productSku, unitPrice, taxRate, quantity);
        _items.Add(item);
        RecalculateTotals();
    }

    public void ApplyCoupon(Guid couponId, decimal discountAmount)
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Sadece bekleyen siparişlere kupon uygulanabilir.", "ORDER_NOT_MODIFIABLE");

        if (discountAmount < 0)
            throw new DomainException("İndirim tutarı negatif olamaz.", "INVALID_DISCOUNT_AMOUNT");

        CouponId = couponId;
        DiscountTotal = Math.Min(discountAmount, SubTotal);
        RecalculateTotals();
    }

    private void RecalculateTotals()
    {
        SubTotal = _items.Sum(x => x.LineTotal);
        GrandTotal = Math.Max(0, SubTotal - DiscountTotal + ShippingCost);
    }

    // Durum Makinesi (State Machine) Geçişleri
    public void MarkAsPaid()
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("Sadece ödeme bekleyen siparişler ödendi olarak işaretlenebilir.", "INVALID_ORDER_TRANSITION");

        if (_items.Count == 0)
            throw new DomainException("Ürünü olmayan sipariş ödenemez.", "EMPTY_ORDER");

        Status = OrderStatus.Paid;
    }

    public void MarkAsPreparing()
    {
        if (Status != OrderStatus.Paid)
            throw new DomainException("Sadece ödemesi alınmış siparişler hazırlanma aşamasına alınabilir.", "INVALID_ORDER_TRANSITION");

        Status = OrderStatus.Preparing;
    }

    public void MarkAsShipped(string cargoCompany, string trackingNumber)
    {
        if (Status != OrderStatus.Preparing)
            throw new DomainException("Sadece hazırlanan siparişler kargoya verilebilir.", "INVALID_ORDER_TRANSITION");

        if (string.IsNullOrWhiteSpace(cargoCompany) || string.IsNullOrWhiteSpace(trackingNumber))
            throw new DomainException("Kargo firması ve takip numarası zorunludur.", "SHIPPING_TRACKING_REQUIRED");

        CargoCompany = cargoCompany.Trim();
        TrackingNumber = trackingNumber.Trim();
        Status = OrderStatus.Shipped;
    }

    public void MarkAsDelivered()
    {
        if (Status != OrderStatus.Shipped)
            throw new DomainException("Sadece kargodaki siparişler teslim edildi olarak işaretlenebilir.", "INVALID_ORDER_TRANSITION");

        Status = OrderStatus.Delivered;
    }

    public void Cancel(string reason)
    {
        if (Status is not (OrderStatus.Pending or OrderStatus.Paid or OrderStatus.Preparing))
            throw new DomainException("Kargoya verilmiş veya tamamlanmış siparişler doğrudan iptal edilemez.", "ORDER_CANNOT_BE_CANCELLED");

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("İptal nedeni belirtilmelidir.", "CANCELLATION_REASON_REQUIRED");

        CancellationReason = reason.Trim();
        Status = OrderStatus.Cancelled;
    }

    public void MarkAsRefunded()
    {
        if (Status is not (OrderStatus.Cancelled or OrderStatus.Delivered))
            throw new DomainException("Sadece iptal edilmiş veya teslim edilmiş siparişler iade edilebilir.", "INVALID_ORDER_TRANSITION");

        Status = OrderStatus.Refunded;
    }
}