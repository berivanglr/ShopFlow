using ShopFlow.Domain.Enums;

namespace ShopFlow.Application.DTOs.Orders;

public sealed record CreateOrderRequest(Guid AddressId, string? CouponCode = null);

public sealed record CancelOrderRequest(string Reason);

public sealed record ShipOrderRequest(string CargoCompany, string TrackingNumber);

public sealed record OrderFilterQuery(
    OrderStatus? Status = null,
    string? Search = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int PageNumber = 1,
    int PageSize = 15);

public sealed record ShippingAddressDto(
    string RecipientName,
    string PhoneNumber,
    string City,
    string District,
    string FullAddress,
    string? ZipCode);

public sealed record OrderItemDto(
    Guid ProductId,
    string ProductName,
    string ProductSku,
    string? ProductSlug,
    string? ProductImageUrl,
    decimal UnitPrice,
    decimal TaxRate,
    int Quantity,
    decimal LineTotal);

public sealed record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    decimal GrandTotal,
    int ItemCount,
    DateTime CreatedAt);

public sealed record OrderDetailDto(
    Guid Id,
    string OrderNumber,
    Guid UserId,
    OrderStatus Status,
    decimal SubTotal,
    decimal DiscountTotal,
    decimal ShippingCost,
    decimal GrandTotal,
    ShippingAddressDto ShippingAddress,
    string? CargoCompany,
    string? TrackingNumber,
    string? CancellationReason,
    DateTime CreatedAt,
    IReadOnlyList<OrderItemDto> Items);