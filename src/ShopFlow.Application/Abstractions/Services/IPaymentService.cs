using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Payments;

namespace ShopFlow.Application.Abstractions.Services;

public interface IPaymentService
{
    Task<Result<PaymentResultDto>> ProcessPaymentAsync(Guid userId, ProcessPaymentRequest request, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<PaymentResultDto>>> GetOrderPaymentsAsync(Guid orderId, Guid requesterUserId, bool isAdminOrManager, CancellationToken cancellationToken = default);
    Task<Result<PaymentResultDto>> RefundOrderPaymentAsync(Guid orderId, CancellationToken cancellationToken = default);
}