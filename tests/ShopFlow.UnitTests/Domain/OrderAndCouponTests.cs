using ShopFlow.Domain.Common;
using ShopFlow.Domain.Entities;
using ShopFlow.Domain.Enums;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.UnitTests.Domain;

public sealed class OrderAndCouponTests
{
    private static ShippingAddress CreateSampleAddress()
        => new("Ahmet Yılmaz", "05551112233", "İstanbul", "Kadıköy", "Moda Cad. No:10");

    [Fact]
    public void Order_StateMachine_ShouldFollowValidLifecycle()
    {
        var order = new Order(Guid.CreateVersion7(), "SF-20261216-ABC123", CreateSampleAddress(), shippingCost: 0m);
        order.AddItem(Guid.CreateVersion7(), "Kulaklık", "SKU-1", 1000m, 20m, 2);

        order.MarkAsPaid();
        order.MarkAsPreparing();
        order.MarkAsShipped("Yurtiçi Kargo", "TRK999");
        order.MarkAsDelivered();

        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Equal(2000m, order.GrandTotal);
    }

    [Fact]
    public void Cancel_WhenOrderIsAlreadyShipped_ShouldThrowDomainException()
    {
        var order = new Order(Guid.CreateVersion7(), "SF-20261216-XYZ", CreateSampleAddress());
        order.AddItem(Guid.CreateVersion7(), "Klavye", "SKU-2", 500m, 20m, 1);
        order.MarkAsPaid();
        order.MarkAsPreparing();
        order.MarkAsShipped("Aras", "ARS123");

        var ex = Assert.Throws<DomainException>(() => order.Cancel("Vazgeçtim"));
        Assert.Equal("ORDER_CANNOT_BE_CANCELLED", ex.Code);
    }

    [Fact]
    public void Coupon_CalculateDiscount_PercentageShouldRespectCartTotal()
    {
        var now = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);
        var coupon = new Coupon("YILBASI20", DiscountType.Percentage, 20m, 50, now.AddDays(10), minCartAmount: 500m);

        var discount = coupon.CalculateDiscount(1000m, now);

        Assert.Equal(200m, discount);
    }

    [Fact]
    public void Coupon_WhenExpired_ShouldThrowDomainException()
    {
        var now = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);
        var coupon = new Coupon("ESKI10", DiscountType.FixedAmount, 100m, 10, now.AddDays(-1));

        var ex = Assert.Throws<DomainException>(() => coupon.CalculateDiscount(500m, now));
        Assert.Equal("COUPON_EXPIRED", ex.Code);
    }
}