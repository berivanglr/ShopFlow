using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Orders;
using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Services;

public sealed class OrderService(
    IOrderRepository orderRepository,
    ICartRepository cartRepository,
    IAddressRepository addressRepository,
    IInventoryRepository inventoryRepository,
    ICouponRepository couponRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IOrderService
{
    private const decimal FreeShippingThreshold = 1500m;
    private const decimal StandardShippingCost = 59.90m;

    public async Task<Result<OrderDetailDto>> CreateFromCartAsync(
        Guid userId,
        CreateOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        var cart = await cartRepository.GetByUserIdAsync(userId, includeDetails: true, cancellationToken);
        if (cart is null || cart.Items.Count == 0)
            return Result.Failure<OrderDetailDto>(Error.Validation("EMPTY_CART", "Sipariş oluşturmak için sepetinizde en az 1 ürün olmalıdır."));

        var address = await addressRepository.GetByIdForUserAsync(request.AddressId, userId, cancellationToken);
        if (address is null)
            return Result.Failure<OrderDetailDto>(Error.NotFound("ADDRESS_NOT_FOUND", "Seçilen teslimat adresi bulunamadı."));

        foreach (var cartItem in cart.Items)
        {
            if (cartItem.Product is null || !cartItem.Product.IsActive)
                return Result.Failure<OrderDetailDto>(Error.Validation("PRODUCT_NOT_AVAILABLE", "Sepetinizdeki ürünlerden biri artık satışta değil."));
        }

        Coupon? coupon = null;
        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var normalizedCode = request.CouponCode.Trim().ToUpperInvariant();
            coupon = await couponRepository.GetByCodeAsync(normalizedCode, cancellationToken);
            if (coupon is null)
                return Result.Failure<OrderDetailDto>(Error.NotFound("COUPON_NOT_FOUND", "Girilen kupon kodu bulunamadı."));
        }

        var productIds = cart.Items.Select(i => i.ProductId).ToList();
        var inventories = await inventoryRepository.GetByProductIdsAsync(productIds, cancellationToken);
        var inventoryMap = inventories.ToDictionary(i => i.ProductId);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var subTotal = cart.Items.Sum(i => i.Product.GetEffectivePrice() * i.Quantity);
        var shippingCost = subTotal >= FreeShippingThreshold ? 0m : StandardShippingCost;
        var orderNumber = GenerateOrderNumber(utcNow);

        Guid createdOrderId = Guid.Empty;

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var order = new Order(userId, orderNumber, address.ToShippingAddress(), shippingCost);

            foreach (var cartItem in cart.Items)
            {
                var product = cartItem.Product;
                if (!inventoryMap.TryGetValue(product.Id, out var inventory))
                    throw new InvalidOperationException($"Ürün stok kaydı bulunamadı: {product.Id}");

                order.AddItem(
                    product.Id,
                    product.Name,
                    product.Sku,
                    product.GetEffectivePrice(),
                    product.TaxRate,
                    cartItem.Quantity);

                inventory.DecreaseStockForSale(cartItem.Quantity, order.Id, $"Sipariş satışı ({order.OrderNumber})");
            }

            if (coupon is not null)
            {
                var discountAmount = coupon.CalculateDiscount(order.SubTotal, utcNow);
                order.ApplyCoupon(coupon.Id, discountAmount);
                coupon.IncrementUsage();
            }

            await orderRepository.AddAsync(order, ct);
            cart.Clear();

            createdOrderId = order.Id;
        }, cancellationToken);

        var createdOrder = await orderRepository.GetByIdAsync(createdOrderId, includeDetails: true, cancellationToken);
        return Result.Success(MapToDetail(createdOrder!));
    }

    public async Task<Result<PagedResult<OrderSummaryDto>>> GetMyOrdersAsync(
        Guid userId,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var paged = await orderRepository.GetPagedByUserAsync(userId, pageNumber, pageSize, cancellationToken);
        var items = paged.Items.Select(MapToSummary).ToList();

        return Result.Success(new PagedResult<OrderSummaryDto>(items, paged.PageNumber, paged.PageSize, paged.TotalCount));
    }

    public async Task<Result<OrderDetailDto>> GetByIdAsync(
        Guid orderId,
        Guid requesterUserId,
        bool isAdminOrManager,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        if (order is null)
            return Result.Failure<OrderDetailDto>(Error.NotFound("ORDER_NOT_FOUND", "Sipariş bulunamadı."));

        if (!isAdminOrManager && order.UserId != requesterUserId)
            return Result.Failure<OrderDetailDto>(Error.Forbidden("ORDER_ACCESS_DENIED", "Bu siparişi görüntüleme yetkiniz yok."));

        return Result.Success(MapToDetail(order));
    }

    public async Task<Result<PagedResult<OrderSummaryDto>>> GetAllForAdminAsync(
        OrderFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var paged = await orderRepository.GetPagedForAdminAsync(query, cancellationToken);
        var items = paged.Items.Select(MapToSummary).ToList();

        return Result.Success(new PagedResult<OrderSummaryDto>(items, paged.PageNumber, paged.PageSize, paged.TotalCount));
    }

    public async Task<Result<OrderDetailDto>> CancelAsync(
        Guid orderId,
        Guid requesterUserId,
        bool isAdminOrManager,
        CancelOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        if (order is null)
            return Result.Failure<OrderDetailDto>(Error.NotFound("ORDER_NOT_FOUND", "Sipariş bulunamadı."));

        if (!isAdminOrManager && order.UserId != requesterUserId)
            return Result.Failure<OrderDetailDto>(Error.Forbidden("ORDER_ACCESS_DENIED", "Bu siparişi iptal etme yetkiniz yok."));

        var productIds = order.Items.Select(i => i.ProductId).ToList();
        var inventories = await inventoryRepository.GetByProductIdsAsync(productIds, cancellationToken);
        var inventoryMap = inventories.ToDictionary(i => i.ProductId);

        await unitOfWork.ExecuteInTransactionAsync(_ =>
        {
            order.Cancel(request.Reason);

            foreach (var item in order.Items)
            {
                if (inventoryMap.TryGetValue(item.ProductId, out var inventory))
                {
                    inventory.RestoreStockFromCancellation(item.Quantity, order.Id, $"Sipariş iptali ({order.OrderNumber})");
                }
            }

            return Task.CompletedTask;
        }, cancellationToken);

        return Result.Success(MapToDetail(order));
    }

    public async Task<Result<OrderDetailDto>> MarkAsPreparingAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        if (order is null)
            return Result.Failure<OrderDetailDto>(Error.NotFound("ORDER_NOT_FOUND", "Sipariş bulunamadı."));

        order.MarkAsPreparing();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(MapToDetail(order));
    }

    public async Task<Result<OrderDetailDto>> ShipAsync(
        Guid orderId,
        ShipOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        if (order is null)
            return Result.Failure<OrderDetailDto>(Error.NotFound("ORDER_NOT_FOUND", "Sipariş bulunamadı."));

        order.MarkAsShipped(request.CargoCompany, request.TrackingNumber);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(MapToDetail(order));
    }

    public async Task<Result<OrderDetailDto>> DeliverAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        if (order is null)
            return Result.Failure<OrderDetailDto>(Error.NotFound("ORDER_NOT_FOUND", "Sipariş bulunamadı."));

        order.MarkAsDelivered();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(MapToDetail(order));
    }

    private static string GenerateOrderNumber(DateTime utcNow)
        => $"SF-{utcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    private static OrderSummaryDto MapToSummary(Order order)
        => new(
            order.Id,
            order.OrderNumber,
            order.Status,
            order.GrandTotal,
            order.Items.Sum(i => i.Quantity),
            order.CreatedAt);

    private static OrderDetailDto MapToDetail(Order order)
    {
        var addressDto = new ShippingAddressDto(
            order.ShippingAddress.RecipientName,
            order.ShippingAddress.PhoneNumber,
            order.ShippingAddress.City,
            order.ShippingAddress.District,
            order.ShippingAddress.FullAddress,
            order.ShippingAddress.ZipCode);

        var items = order.Items
            .Select(i =>
            {
                var mainImage = i.Product?.Images.FirstOrDefault(img => img.IsMain)?.ImageUrl
                    ?? i.Product?.Images.OrderBy(img => img.DisplayOrder).FirstOrDefault()?.ImageUrl;

                return new OrderItemDto(
                    i.ProductId,
                    i.ProductName,
                    i.ProductSku,
                    i.Product?.Slug,
                    mainImage,
                    i.UnitPrice,
                    i.TaxRate,
                    i.Quantity,
                    i.LineTotal);
            })
            .ToList();

        return new OrderDetailDto(
            order.Id,
            order.OrderNumber,
            order.UserId,
            order.Status,
            order.SubTotal,
            order.DiscountTotal,
            order.ShippingCost,
            order.GrandTotal,
            addressDto,
            order.CargoCompany,
            order.TrackingNumber,
            order.CancellationReason,
            order.CreatedAt,
            items);
    }
}