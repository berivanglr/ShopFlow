using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Orders;
using ShopFlow.Domain.Common;

namespace ShopFlow.Api.Controllers;

[Authorize]
public sealed class OrdersController(
    IOrderService orderService,
    ICurrentUserService currentUserService) : ApiControllerBase
{
    private bool IsAdminOrManager =>
        currentUserService.IsInRole(AppRoles.Admin) ||
        currentUserService.IsInRole(AppRoles.Manager);

    [HttpPost]
    public async Task<IActionResult> CreateFromCart(
        [FromBody] CreateOrderRequest request,
        [FromServices] IValidator<CreateOrderRequest> validator,
        CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<OrderDetailDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await orderService.CreateFromCartAsync(currentUserService.UserId.Value, request, cancellationToken));
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyOrders(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (currentUserService.UserId is null) return Unauthorized();
        return HandleResult(await orderService.GetMyOrdersAsync(currentUserService.UserId.Value, pageNumber, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();
        return HandleResult(await orderService.GetByIdAsync(id, currentUserService.UserId.Value, IsAdminOrManager, cancellationToken));
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(
        Guid id,
        [FromBody] CancelOrderRequest request,
        [FromServices] IValidator<CancelOrderRequest> validator,
        CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<OrderDetailDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await orderService.CancelAsync(id, currentUserService.UserId.Value, IsAdminOrManager, request, cancellationToken));
    }

    [HttpGet("admin")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> GetAllForAdmin(
        [FromQuery] OrderFilterQuery query,
        CancellationToken cancellationToken)
        => HandleResult(await orderService.GetAllForAdminAsync(query, cancellationToken));

    [HttpPatch("{id:guid}/preparing")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> MarkAsPreparing(Guid id, CancellationToken cancellationToken)
        => HandleResult(await orderService.MarkAsPreparingAsync(id, cancellationToken));

    [HttpPatch("{id:guid}/ship")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> Ship(
        Guid id,
        [FromBody] ShipOrderRequest request,
        [FromServices] IValidator<ShipOrderRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<OrderDetailDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await orderService.ShipAsync(id, request, cancellationToken));
    }

    [HttpPatch("{id:guid}/deliver")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> Deliver(Guid id, CancellationToken cancellationToken)
        => HandleResult(await orderService.DeliverAsync(id, cancellationToken));
}