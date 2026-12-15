using ShopFlow.Domain.Common;
using ShopFlow.Domain.Enums;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class Coupon : BaseEntity
{
    public string Code { get; private set; }
    public DiscountType DiscountType { get; private set; }
    public decimal DiscountValue { get; private set; }
    public decimal? MinCartAmount { get; private set; }
    public int MaxUsageCount { get; private set; }
    public int UsedCount { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public bool IsActive { get; private set; }

    private Coupon()
    {
        Code = null!;
    }

    public Coupon(
        string code,
        DiscountType discountType,
        decimal discountValue,
        int maxUsageCount,
        DateTime expiresAt,
        decimal? minCartAmount = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Kupon kodu boş olamaz.", "COUPON_CODE_REQUIRED");

        if (discountValue <= 0)
            throw new DomainException("İndirim değeri sıfırdan büyük olmalıdır.", "INVALID_COUPON_VALUE");

        if (discountType == DiscountType.Percentage && discountValue > 100)
            throw new DomainException("Yüzdelik indirim %100'den büyük olamaz.", "INVALID_PERCENTAGE_COUPON");

        if (maxUsageCount <= 0)
            throw new DomainException("Maksimum kullanım sayısı en az 1 olmalıdır.", "INVALID_COUPON_USAGE_LIMIT");

        if (minCartAmount.HasValue && minCartAmount.Value < 0)
            throw new DomainException("Minimum sepet tutarı negatif olamaz.", "INVALID_MIN_CART_AMOUNT");

        Code = code.Trim().ToUpperInvariant();
        DiscountType = discountType;
        DiscountValue = discountValue;
        MaxUsageCount = maxUsageCount;
        ExpiresAt = expiresAt;
        MinCartAmount = minCartAmount;
        IsActive = true;
    }

    public decimal CalculateDiscount(decimal cartSubTotal, DateTime utcNow)
    {
        ValidateCanBeUsed(cartSubTotal, utcNow);

        var discount = DiscountType switch
        {
            DiscountType.Percentage => Math.Round(cartSubTotal * (DiscountValue / 100m), 2),
            DiscountType.FixedAmount => DiscountValue,
            _ => throw new DomainException("Desteklenmeyen indirim türü.", "UNSUPPORTED_DISCOUNT_TYPE")
        };

        // İndirim sepet tutarından büyük olamaz
        return Math.Min(discount, cartSubTotal);
    }

    public void ValidateCanBeUsed(decimal cartSubTotal, DateTime utcNow)
    {
        if (!IsActive)
            throw new DomainException("Bu kupon aktif değil.", "COUPON_INACTIVE");

        if (ExpiresAt <= utcNow)
            throw new DomainException("Bu kuponun süresi dolmuş.", "COUPON_EXPIRED");

        if (UsedCount >= MaxUsageCount)
            throw new DomainException("Bu kuponun kullanım limiti dolmuş.", "COUPON_LIMIT_REACHED");

        if (MinCartAmount.HasValue && cartSubTotal < MinCartAmount.Value)
            throw new DomainException(
                $"Bu kuponu kullanmak için minimum sepet tutarı {MinCartAmount.Value:N2} TL olmalıdır.",
                "COUPON_MIN_CART_NOT_MET");
    }

    public void IncrementUsage()
    {
        if (UsedCount >= MaxUsageCount)
            throw new DomainException("Kupon kullanım limiti aşıldı.", "COUPON_LIMIT_REACHED");

        UsedCount++;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}