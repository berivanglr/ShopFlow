using ShopFlow.Domain.Enums;

namespace ShopFlow.Application.DTOs.Marketing;

public sealed record CreateCouponRequest(
    string Code,
    DiscountType DiscountType,
    decimal DiscountValue,
    int MaxUsageCount,
    DateTime ExpiresAt,
    decimal? MinCartAmount = null);

public sealed record ValidateCouponRequest(string Code, decimal CartSubTotal);

public sealed record CouponValidationResultDto(
    string Code,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal CalculatedDiscount);

public sealed record CouponDto(
    Guid Id,
    string Code,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal? MinCartAmount,
    int MaxUsageCount,
    int UsedCount,
    DateTime ExpiresAt,
    bool IsActive);