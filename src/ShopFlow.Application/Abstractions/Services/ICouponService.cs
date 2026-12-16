using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Marketing;

namespace ShopFlow.Application.Abstractions.Services;

public interface ICouponService
{
    Task<Result<IReadOnlyList<CouponDto>>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> CreateAsync(CreateCouponRequest request, CancellationToken cancellationToken = default);
    Task<Result<CouponValidationResultDto>> ValidateAsync(ValidateCouponRequest request, CancellationToken cancellationToken = default);
    Task<Result<CouponDto>> ToggleActiveAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}