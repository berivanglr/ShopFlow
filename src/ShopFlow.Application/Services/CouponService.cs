using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Marketing;
using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Services;

public sealed class CouponService(
    ICouponRepository couponRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICouponService
{
    public async Task<Result<IReadOnlyList<CouponDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var coupons = await couponRepository.GetAllAsync(cancellationToken);
        var dtos = coupons
            .OrderByDescending(c => c.CreatedAt)
            .Select(MapToDto)
            .ToList();

        return Result.Success<IReadOnlyList<CouponDto>>(dtos);
    }

    public async Task<Result<CouponDto>> CreateAsync(CreateCouponRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        if (await couponRepository.ExistsByCodeAsync(normalizedCode, null, cancellationToken))
            return Result.Failure<CouponDto>(Error.Conflict("COUPON_EXISTS", $"'{normalizedCode}' kupon kodu zaten mevcut."));

        var coupon = new Coupon(
            normalizedCode,
            request.DiscountType,
            request.DiscountValue,
            request.MaxUsageCount,
            request.ExpiresAt.ToUniversalTime(),
            request.MinCartAmount);

        await couponRepository.AddAsync(coupon, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(MapToDto(coupon));
    }

    public async Task<Result<CouponValidationResultDto>> ValidateAsync(
        ValidateCouponRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        var coupon = await couponRepository.GetByCodeAsync(normalizedCode, cancellationToken);
        if (coupon is null)
            return Result.Failure<CouponValidationResultDto>(Error.NotFound("COUPON_NOT_FOUND", "Kupon kodu bulunamadı."));

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var discount = coupon.CalculateDiscount(request.CartSubTotal, utcNow);

        return Result.Success(new CouponValidationResultDto(
            coupon.Code,
            coupon.DiscountType,
            coupon.DiscountValue,
            discount));
    }

    public async Task<Result<CouponDto>> ToggleActiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var coupon = await couponRepository.GetByIdAsync(id, cancellationToken);
        if (coupon is null)
            return Result.Failure<CouponDto>(Error.NotFound("COUPON_NOT_FOUND", "Kupon bulunamadı."));

        if (coupon.IsActive) coupon.Deactivate();
        else coupon.Activate();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(MapToDto(coupon));
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var coupon = await couponRepository.GetByIdAsync(id, cancellationToken);
        if (coupon is null)
            return Result.Failure(Error.NotFound("COUPON_NOT_FOUND", "Kupon bulunamadı."));

        couponRepository.Remove(coupon);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static CouponDto MapToDto(Coupon coupon)
        => new(
            coupon.Id,
            coupon.Code,
            coupon.DiscountType,
            coupon.DiscountValue,
            coupon.MinCartAmount,
            coupon.MaxUsageCount,
            coupon.UsedCount,
            coupon.ExpiresAt,
            coupon.IsActive);
}