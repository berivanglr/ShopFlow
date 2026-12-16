using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Cart;

namespace ShopFlow.Api.Controllers;

public sealed class CartController(
    ICartService cartService,
    ICurrentUserService currentUserService) : ApiControllerBase
{
    private string? GuestId => Request.Headers["X-Guest-Id"].FirstOrDefault();

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetCart(CancellationToken cancellationToken)
        => HandleResult(await cartService.GetCartAsync(currentUserService.UserId, GuestId, cancellationToken));

    [HttpPost("items")]
    [AllowAnonymous]
    public async Task<IActionResult> AddItem(
        [FromBody] AddToCartRequest request,
        [FromServices] IValidator<AddToCartRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<CartDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await cartService.AddItemAsync(currentUserService.UserId, GuestId, request, cancellationToken));
    }

    [HttpPut("items/{productId:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> UpdateItemQuantity(
        Guid productId,
        [FromBody] UpdateCartItemRequest request,
        [FromServices] IValidator<UpdateCartItemRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<CartDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await cartService.UpdateItemQuantityAsync(currentUserService.UserId, GuestId, productId, request, cancellationToken));
    }

    [HttpDelete("items/{productId:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> RemoveItem(Guid productId, CancellationToken cancellationToken)
        => HandleResult(await cartService.RemoveItemAsync(currentUserService.UserId, GuestId, productId, cancellationToken));

    [HttpDelete]
    [AllowAnonymous]
    public async Task<IActionResult> Clear(CancellationToken cancellationToken)
        => HandleResult(await cartService.ClearCartAsync(currentUserService.UserId, GuestId, cancellationToken));

    [HttpPost("merge")]
    [Authorize]
    public async Task<IActionResult> Merge(
        [FromBody] MergeCartRequest request,
        [FromServices] IValidator<MergeCartRequest> validator,
        CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<CartDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await cartService.MergeGuestCartAsync(currentUserService.UserId.Value, request.GuestId, cancellationToken));
    }
}