using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Cart;
using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Services;

public sealed class CartService(
    ICartRepository cartRepository,
    IProductRepository productRepository,
    IUnitOfWork unitOfWork) : ICartService
{
    public async Task<Result<CartDto>> GetCartAsync(
        Guid? userId,
        string? guestId,
        CancellationToken cancellationToken = default)
    {
        var cart = await FindCartAsync(userId, guestId, cancellationToken);
        if (cart is null)
            return Result.Success(new CartDto(Guid.Empty, [], 0, 0m));

        return Result.Success(MapToDto(cart));
    }

    public async Task<Result<CartDto>> AddItemAsync(
        Guid? userId,
        string? guestId,
        AddToCartRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!userId.HasValue && string.IsNullOrWhiteSpace(guestId))
            return Result.Failure<CartDto>(Error.Validation("CART_OWNER_REQUIRED", "Sepet işlemi için oturum açın veya X-Guest-Id başlığı gönderin."));

        var product = await productRepository.GetByIdAsync(request.ProductId, includeDetails: true, cancellationToken);
        if (product is null || !product.IsActive)
            return Result.Failure<CartDto>(Error.NotFound("PRODUCT_NOT_AVAILABLE", "Ürün bulunamadı veya satışta değil."));

        var cart = await FindCartAsync(userId, guestId, cancellationToken);
        var isNewCart = cart is null;

        if (cart is null)
        {
            cart = userId.HasValue
                ? Cart.CreateForUser(userId.Value)
                : Cart.CreateForGuest(guestId!);
        }

        var existingQty = cart.Items.FirstOrDefault(i => i.ProductId == request.ProductId)?.Quantity ?? 0;
        var targetQty = existingQty + request.Quantity;
        var availableStock = product.Inventory?.AvailableQuantity ?? 0;

        if (availableStock < targetQty)
        {
            return Result.Failure<CartDto>(Error.Validation(
                "INSUFFICIENT_STOCK",
                $"Stok yetersiz. Maksimum ekleyebileceğiniz adet: {availableStock}."));
        }

        cart.AddItem(product.Id, request.Quantity);

        if (isNewCart)
            await cartRepository.AddAsync(cart, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var updatedCart = await FindCartAsync(userId, guestId, cancellationToken);
        return Result.Success(MapToDto(updatedCart!));
    }

    public async Task<Result<CartDto>> UpdateItemQuantityAsync(
        Guid? userId,
        string? guestId,
        Guid productId,
        UpdateCartItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var cart = await FindCartAsync(userId, guestId, cancellationToken);
        if (cart is null)
            return Result.Failure<CartDto>(Error.NotFound("CART_NOT_FOUND", "Sepet bulunamadı."));

        if (request.Quantity > 0)
        {
            var product = await productRepository.GetByIdAsync(productId, includeDetails: true, cancellationToken);
            if (product is null || !product.IsActive)
                return Result.Failure<CartDto>(Error.NotFound("PRODUCT_NOT_AVAILABLE", "Ürün artık satışta değil."));

            var availableStock = product.Inventory?.AvailableQuantity ?? 0;
            if (availableStock < request.Quantity)
            {
                return Result.Failure<CartDto>(Error.Validation(
                    "INSUFFICIENT_STOCK",
                    $"Stok yetersiz. Mevcut satılabilir stok: {availableStock}."));
            }
        }

        cart.UpdateItemQuantity(productId, request.Quantity);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var updatedCart = await FindCartAsync(userId, guestId, cancellationToken);
        return Result.Success(MapToDto(updatedCart!));
    }

    public async Task<Result<CartDto>> RemoveItemAsync(
        Guid? userId,
        string? guestId,
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var cart = await FindCartAsync(userId, guestId, cancellationToken);
        if (cart is null)
            return Result.Failure<CartDto>(Error.NotFound("CART_NOT_FOUND", "Sepet bulunamadı."));

        cart.RemoveItem(productId);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var updatedCart = await FindCartAsync(userId, guestId, cancellationToken);
        return Result.Success(MapToDto(updatedCart!));
    }

    public async Task<Result> ClearCartAsync(
        Guid? userId,
        string? guestId,
        CancellationToken cancellationToken = default)
    {
        var cart = await FindCartAsync(userId, guestId, cancellationToken);
        if (cart is null)
            return Result.Success();

        cart.Clear();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<CartDto>> MergeGuestCartAsync(
        Guid userId,
        string guestId,
        CancellationToken cancellationToken = default)
    {
        var guestCart = await cartRepository.GetByGuestIdAsync(guestId.Trim(), includeDetails: true, cancellationToken);
        var userCart = await cartRepository.GetByUserIdAsync(userId, includeDetails: true, cancellationToken);

        if (guestCart is null || guestCart.Items.Count == 0)
            return Result.Success(userCart is null ? new CartDto(Guid.Empty, [], 0, 0m) : MapToDto(userCart));

        if (userCart is null)
        {
            guestCart.AssignToUser(userId);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var assigned = await cartRepository.GetByUserIdAsync(userId, includeDetails: true, cancellationToken);
            return Result.Success(MapToDto(assigned!));
        }

        foreach (var guestItem in guestCart.Items)
        {
            if (guestItem.Product is null || !guestItem.Product.IsActive)
                continue;

            var availableStock = guestItem.Product.Inventory?.AvailableQuantity ?? 0;
            if (availableStock <= 0)
                continue;

            var existingQty = userCart.Items.FirstOrDefault(x => x.ProductId == guestItem.ProductId)?.Quantity ?? 0;
            var allowedAdd = Math.Min(guestItem.Quantity, Math.Max(0, availableStock - existingQty));

            if (allowedAdd > 0)
                userCart.AddItem(guestItem.ProductId, allowedAdd);
        }

        cartRepository.Remove(guestCart);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var merged = await cartRepository.GetByUserIdAsync(userId, includeDetails: true, cancellationToken);
        return Result.Success(MapToDto(merged!));
    }

    private Task<Cart?> FindCartAsync(Guid? userId, string? guestId, CancellationToken cancellationToken)
    {
        if (userId.HasValue)
            return cartRepository.GetByUserIdAsync(userId.Value, includeDetails: true, cancellationToken);

        if (!string.IsNullOrWhiteSpace(guestId))
            return cartRepository.GetByGuestIdAsync(guestId.Trim(), includeDetails: true, cancellationToken);

        return Task.FromResult<Cart?>(null);
    }

    private static CartDto MapToDto(Cart cart)
    {
        var itemDtos = new List<CartItemDto>();

        foreach (var item in cart.Items)
        {
            if (item.Product is null)
                continue;

            var unitPrice = item.Product.GetEffectivePrice();
            var originalPrice = item.Product.DiscountPrice.HasValue ? item.Product.Price : (decimal?)null;
            var availableStock = item.Product.Inventory?.AvailableQuantity ?? 0;
            var isAvailable = item.Product.IsActive && availableStock >= item.Quantity;
            var mainImage = item.Product.Images.FirstOrDefault(i => i.IsMain)?.ImageUrl
                ?? item.Product.Images.OrderBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl;

            itemDtos.Add(new CartItemDto(
                item.ProductId,
                item.Product.Name,
                item.Product.Slug,
                mainImage,
                unitPrice,
                originalPrice,
                item.Quantity,
                availableStock,
                unitPrice * item.Quantity,
                isAvailable));
        }

        var totalItems = itemDtos.Sum(x => x.Quantity);
        var subTotal = itemDtos.Sum(x => x.LineTotal);

        return new CartDto(cart.Id, itemDtos, totalItems, subTotal);
    }
}