using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;
using ShopFlow.Domain.Common;

namespace ShopFlow.Api.Controllers;

[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
public sealed class StockController(IInventoryService inventoryService) : ApiControllerBase
{
    [HttpGet("product/{productId:guid}")]
    public async Task<IActionResult> GetByProductId(Guid productId, CancellationToken cancellationToken)
        => HandleResult(await inventoryService.GetByProductIdAsync(productId, cancellationToken));

    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStockAlerts(CancellationToken cancellationToken)
        => HandleResult(await inventoryService.GetLowStockAlertsAsync(cancellationToken));

    [HttpPost("product/{productId:guid}/add")]
    public async Task<IActionResult> AddStock(
        Guid productId,
        [FromBody] AdjustStockRequest request,
        [FromServices] IValidator<AdjustStockRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<InventoryDetailDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await inventoryService.AddStockAsync(productId, request, cancellationToken));
    }

    [HttpPost("product/{productId:guid}/adjust")]
    public async Task<IActionResult> AdjustStock(
        Guid productId,
        [FromBody] AdjustStockRequest request,
        [FromServices] IValidator<AdjustStockRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<InventoryDetailDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await inventoryService.AdjustStockAsync(productId, request, cancellationToken));
    }

    [HttpPatch("product/{productId:guid}/threshold")]
    public async Task<IActionResult> UpdateThreshold(
        Guid productId,
        [FromBody] UpdateStockThresholdRequest request,
        [FromServices] IValidator<UpdateStockThresholdRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<InventoryDetailDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await inventoryService.UpdateCriticalThresholdAsync(productId, request, cancellationToken));
    }
}