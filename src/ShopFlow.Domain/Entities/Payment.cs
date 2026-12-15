using ShopFlow.Domain.Common;
using ShopFlow.Domain.Enums;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class Payment : BaseEntity
{
    public Guid OrderId { get; private set; }
    public Order Order { get; private set; } = null!;

    public string Provider { get; private set; } // Örn: "Fake", "Iyzico"
    public string? TransactionId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public string? RawResponse { get; private set; }

    private Payment()
    {
        Provider = null!;
    }

    public Payment(Guid orderId, string provider, decimal amount)
    {
        if (orderId == Guid.Empty)
            throw new DomainException("Geçerli bir sipariş ID belirtilmelidir.", "INVALID_ORDER_ID");

        if (string.IsNullOrWhiteSpace(provider))
            throw new DomainException("Ödeme sağlayıcısı belirtilmelidir.", "PAYMENT_PROVIDER_REQUIRED");

        if (amount <= 0)
            throw new DomainException("Ödeme tutarı sıfırdan büyük olmalıdır.", "INVALID_PAYMENT_AMOUNT");

        OrderId = orderId;
        Provider = provider.Trim();
        Amount = amount;
        Status = PaymentStatus.Pending;
    }

    public void MarkSucceeded(string transactionId, string? rawResponse = null)
    {
        if (string.IsNullOrWhiteSpace(transactionId))
            throw new DomainException("Ödeme işlem numarası (TransactionId) zorunludur.", "TRANSACTION_ID_REQUIRED");

        Status = PaymentStatus.Succeeded;
        TransactionId = transactionId.Trim();
        RawResponse = rawResponse;
        FailureReason = null;
    }

    public void MarkFailed(string failureReason, string? rawResponse = null)
    {
        Status = PaymentStatus.Failed;
        FailureReason = string.IsNullOrWhiteSpace(failureReason) ? "Ödeme başarısız oldu." : failureReason.Trim();
        RawResponse = rawResponse;
    }

    public void MarkRefunded(string? rawResponse = null)
    {
        if (Status != PaymentStatus.Succeeded)
            throw new DomainException("Sadece başarılı ödemeler iade edilebilir.", "INVALID_REFUND_STATE");

        Status = PaymentStatus.Refunded;
        RawResponse = rawResponse;
    }
}