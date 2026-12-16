using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Payments;
using ShopFlow.Domain.Entities;
using ShopFlow.Domain.Enums;

namespace ShopFlow.Application.Services;

public sealed class PaymentService(
    IOrderRepository orderRepository,
    IPaymentRepository paymentRepository,
    IInventoryRepository inventoryRepository,
    IPaymentGateway paymentGateway,
    IUnitOfWork unitOfWork) : IPaymentService
{
    public async Task<Result<PaymentResultDto>> ProcessPaymentAsync(
        Guid userId,
        ProcessPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, includeDetails: true, cancellationToken);
        if (order is null)
            return Result.Failure<PaymentResultDto>(Error.NotFound("ORDER_NOT_FOUND", "Sipariş bulunamadı."));

        if (order.UserId != userId)
            return Result.Failure<PaymentResultDto>(Error.Forbidden("ORDER_ACCESS_DENIED", "Bu sipariş için ödeme yapma yetkiniz yok."));

        if (order.Status != OrderStatus.Pending)
            return Result.Failure<PaymentResultDto>(Error.Validation("ORDER_ALREADY_PROCESSED", "Yalnızca ödeme bekleyen siparişler için ödeme yapılabilir."));

        var gatewayRequest = new PaymentGatewayRequest(
            order.Id,
            order.OrderNumber,
            order.GrandTotal,
            request.CardHolderName,
            request.CardNumber,
            request.ExpireMonth,
            request.ExpireYear,
            request.Cvc);

        var gatewayResponse = await paymentGateway.ChargeAsync(gatewayRequest, cancellationToken);
        var payment = new Payment(order.Id, paymentGateway.ProviderName, order.GrandTotal);

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (gatewayResponse.Succeeded)
            {
                payment.MarkSucceeded(gatewayResponse.TransactionId!, gatewayResponse.RawResponse);
                order.MarkAsPaid();
            }
            else
            {
                payment.MarkFailed(gatewayResponse.ErrorMessage ?? "Ödeme reddedildi.", gatewayResponse.RawResponse);
            }

            await paymentRepository.AddAsync(payment, ct);
        }, cancellationToken);

        return Result.Success(MapToDto(payment));
    }

    public async Task<Result<IReadOnlyList<PaymentResultDto>>> GetOrderPaymentsAsync(
        Guid orderId,
        Guid requesterUserId,
        bool isAdminOrManager,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, includeDetails: false, cancellationToken);
        if (order is null)
            return Result.Failure<IReadOnlyList<PaymentResultDto>>(Error.NotFound("ORDER_NOT_FOUND", "Sipariş bulunamadı."));

        if (!isAdminOrManager && order.UserId != requesterUserId)
            return Result.Failure<IReadOnlyList<PaymentResultDto>>(Error.Forbidden("ORDER_ACCESS_DENIED", "Bu siparişin ödeme geçmişini görme yetkiniz yok."));

        var payments = await paymentRepository.GetByOrderIdAsync(orderId, cancellationToken);
        return Result.Success<IReadOnlyList<PaymentResultDto>>(payments.Select(MapToDto).ToList());
    }

    public async Task<Result<PaymentResultDto>> RefundOrderPaymentAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, includeDetails: true, cancellationToken);
        if (order is null)
            return Result.Failure<PaymentResultDto>(Error.NotFound("ORDER_NOT_FOUND", "Sipariş bulunamadı."));

        var payment = await paymentRepository.GetSucceededByOrderIdAsync(orderId, cancellationToken);
        if (payment is null || string.IsNullOrWhiteSpace(payment.TransactionId))
            return Result.Failure<PaymentResultDto>(Error.NotFound("PAYMENT_NOT_FOUND", "İade edilecek başarılı bir ödeme kaydı bulunamadı."));

        var refundResponse = await paymentGateway.RefundAsync(payment.TransactionId, payment.Amount, cancellationToken);
        if (!refundResponse.Succeeded)
            return Result.Failure<PaymentResultDto>(Error.Failure("REFUND_FAILED", refundResponse.ErrorMessage ?? "İade işlemi başarısız."));

        var shouldRestoreStock = order.Status == OrderStatus.Delivered;
        IReadOnlyList<Inventory> inventories = shouldRestoreStock
            ? await inventoryRepository.GetByProductIdsAsync(order.Items.Select(i => i.ProductId), cancellationToken)
            : [];
        var inventoryMap = inventories.ToDictionary(i => i.ProductId);

        await unitOfWork.ExecuteInTransactionAsync(_ =>
        {
            payment.MarkRefunded(refundResponse.RawResponse);
            order.MarkAsRefunded();

            if (shouldRestoreStock)
            {
                foreach (var item in order.Items)
                {
                    if (inventoryMap.TryGetValue(item.ProductId, out var inventory))
                    {
                        inventory.RestoreStockFromCancellation(item.Quantity, order.Id, $"Teslim edilmiş sipariş iadesi ({order.OrderNumber})");
                    }
                }
            }

            return Task.CompletedTask;
        }, cancellationToken);

        return Result.Success(MapToDto(payment));
    }

    private static PaymentResultDto MapToDto(Payment payment)
        => new(
            payment.Id,
            payment.OrderId,
            payment.Provider,
            payment.TransactionId,
            payment.Amount,
            payment.Status,
            payment.FailureReason,
            payment.CreatedAt);
}