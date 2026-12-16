using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Auth;
using ShopFlow.Application.DTOs.Users;

namespace ShopFlow.Application.Abstractions.Services;

public interface IProfileService
{
    Task<Result<ProfileSummaryDto>> GetSummaryAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result<AuthResponse>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<Result> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
}