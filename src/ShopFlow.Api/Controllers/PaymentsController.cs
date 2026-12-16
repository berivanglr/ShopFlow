using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Payments;
using ShopFlow.Domain.Common;

namespace ShopFlow.Api.Controllers;

[Authorize]
public sealed class PaymentsController(
    IPaymentService paymentService,
    ICurrentUserService currentUserService) : ApiControllerBase
{
    private bool IsAdminOrManager =>
        currentUserService.IsInRole(AppRoles.Admin) ||
        currentUserService.IsInRole(AppRoles.Manager);

    [HttpPost("pay")]
    public async Task<IActionResult> Pay(
        [FromBody] ProcessPaymentRequest request,
        [FromServices] IValidator<ProcessPaymentRequest> validator,
        CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<PaymentResultDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await paymentService.ProcessPaymentAsync(currentUserService.UserId.Value, request, cancellationToken));
    }

    [HttpGet("order/{orderId:guid}")]
    public async Task<IActionResult> GetOrderPayments(Guid orderId, CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();
        return HandleResult(await paymentService.GetOrderPaymentsAsync(orderId, currentUserService.UserId.Value, IsAdminOrManager, cancellationToken));
    }

    [HttpPost("order/{orderId:guid}/refund")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> Refund(Guid orderId, CancellationToken cancellationToken)
        => HandleResult(await paymentService.RefundOrderPaymentAsync(orderId, cancellationToken));
}