namespace ShopFlow.Application.DTOs.Cart;

public sealed record AddToCartRequest(Guid ProductId, int Quantity = 1);

public sealed record UpdateCartItemRequest(int Quantity);

public sealed record MergeCartRequest(string GuestId);

public sealed record CartItemDto(
    Guid ProductId,
    string ProductName,
    string ProductSlug,
    string? MainImageUrl,
    decimal UnitPrice,
    decimal? OriginalPrice,
    int Quantity,
    int AvailableStock,
    decimal LineTotal,
    bool IsAvailable);

public sealed record CartDto(
    Guid Id,
    IReadOnlyList<CartItemDto> Items,
    int TotalItemCount,
    decimal SubTotal);