using ShopFlow.Domain.Enums;

namespace ShopFlow.Application.DTOs.Payments;

public sealed record ProcessPaymentRequest(
    Guid OrderId,
    string CardHolderName,
    string CardNumber,
    string ExpireMonth,
    string ExpireYear,
    string Cvc);

public sealed record PaymentResultDto(
    Guid PaymentId,
    Guid OrderId,
    string Provider,
    string? TransactionId,
    decimal Amount,
    PaymentStatus Status,
    string? FailureReason,
    DateTime CreatedAt);

public sealed record PaymentGatewayRequest(
    Guid OrderId,
    string OrderNumber,
    decimal Amount,
    string CardHolderName,
    string CardNumber,
    string ExpireMonth,
    string ExpireYear,
    string Cvc);

public sealed record PaymentGatewayResponse(
    bool Succeeded,
    string? TransactionId,
    string? ErrorMessage,
    string? RawResponse);