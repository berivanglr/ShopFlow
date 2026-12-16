using ShopFlow.Application.DTOs.Payments;

namespace ShopFlow.Application.Abstractions.Services;

public interface IPaymentGateway
{
    string ProviderName { get; }
    Task<PaymentGatewayResponse> ChargeAsync(PaymentGatewayRequest request, CancellationToken cancellationToken = default);
    Task<PaymentGatewayResponse> RefundAsync(string transactionId, decimal amount, CancellationToken cancellationToken = default);
}