using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Cart;

namespace ShopFlow.Application.Abstractions.Services;

public interface ICartService
{
    Task<Result<CartDto>> GetCartAsync(Guid? userId, string? guestId, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> AddItemAsync(Guid? userId, string? guestId, AddToCartRequest request, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> UpdateItemQuantityAsync(Guid? userId, string? guestId, Guid productId, UpdateCartItemRequest request, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> RemoveItemAsync(Guid? userId, string? guestId, Guid productId, CancellationToken cancellationToken = default);
    Task<Result> ClearCartAsync(Guid? userId, string? guestId, CancellationToken cancellationToken = default);
    Task<Result<CartDto>> MergeGuestCartAsync(Guid userId, string guestId, CancellationToken cancellationToken = default);
}