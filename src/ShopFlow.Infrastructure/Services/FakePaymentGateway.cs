using System.Text.Json;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.DTOs.Payments;

namespace ShopFlow.Infrastructure.Services;

public sealed class FakePaymentGateway : IPaymentGateway
{
    public string ProviderName => "Fake";

    public Task<PaymentGatewayResponse> ChargeAsync(
        PaymentGatewayRequest request,
        CancellationToken cancellationToken = default)
    {
        // Test amaçlı başarısız ödeme simülasyonu: sonu 0000 ile biten kartlar reddedilir
        if (request.CardNumber.EndsWith("0000", StringComparison.Ordinal))
        {
            var failRaw = JsonSerializer.Serialize(new { status = "failure", code = "INSUFFICIENT_FUNDS" });
            return Task.FromResult(new PaymentGatewayResponse(
                false,
                null,
                "Kart limiti yetersiz veya banka işlemi reddetti.",
                failRaw));
        }

        var transactionId = $"FAKE-TX-{Guid.NewGuid():N}"[..24].ToUpperInvariant();
        var successRaw = JsonSerializer.Serialize(new
        {
            status = "success",
            orderNumber = request.OrderNumber,
            transactionId,
            amount = request.Amount
        });

        return Task.FromResult(new PaymentGatewayResponse(true, transactionId, null, successRaw));
    }

    public Task<PaymentGatewayResponse> RefundAsync(
        string transactionId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        var raw = JsonSerializer.Serialize(new { status = "refunded", transactionId, amount });
        return Task.FromResult(new PaymentGatewayResponse(true, transactionId, null, raw));
    }
}