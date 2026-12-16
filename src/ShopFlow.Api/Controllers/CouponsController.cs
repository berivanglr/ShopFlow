using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Marketing;
using ShopFlow.Domain.Common;

namespace ShopFlow.Api.Controllers;

public sealed class CouponsController(ICouponService couponService) : ApiControllerBase
{
    [HttpPost("validate")]
    [AllowAnonymous]
    public async Task<IActionResult> Validate(
        [FromBody] ValidateCouponRequest request,
        [FromServices] IValidator<ValidateCouponRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<CouponValidationResultDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await couponService.ValidateAsync(request, cancellationToken));
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => HandleResult(await couponService.GetAllAsync(cancellationToken));

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> Create(
        [FromBody] CreateCouponRequest request,
        [FromServices] IValidator<CreateCouponRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<CouponDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await couponService.CreateAsync(request, cancellationToken));
    }

    [HttpPatch("{id:guid}/toggle")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken cancellationToken)
        => HandleResult(await couponService.ToggleActiveAsync(id, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        => HandleResult(await couponService.DeleteAsync(id, cancellationToken));
}