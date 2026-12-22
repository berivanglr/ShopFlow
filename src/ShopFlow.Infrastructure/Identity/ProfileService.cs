using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Auth;
using ShopFlow.Application.DTOs.Users;
using ShopFlow.Domain.Enums;
using ShopFlow.Infrastructure.Persistence;

namespace ShopFlow.Infrastructure.Identity;

public sealed class ProfileService(
    UserManager<AppUser> userManager,
    ShopFlowDbContext dbContext,
    JwtTokenGenerator tokenGenerator,
    IOptions<JwtSettings> jwtOptions,
    TimeProvider timeProvider) : IProfileService
{
    private readonly JwtSettings _jwtSettings = jwtOptions.Value;

    public async Task<Result<ProfileSummaryDto>> GetSummaryAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result.Failure<ProfileSummaryDto>(Error.NotFound("USER_NOT_FOUND", "Kullanıcı bulunamadı."));

        var roles = await userManager.GetRolesAsync(user);

        var userOrders = dbContext.Orders.AsNoTracking().Where(o => o.UserId == userId);
        var totalOrders = await userOrders.CountAsync(cancellationToken);
        var totalSpent = await userOrders
            .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Refunded)
            .SumAsync(o => (decimal?)o.GrandTotal, cancellationToken) ?? 0m;

        var addressCount = await dbContext.Addresses.CountAsync(a => a.UserId == userId, cancellationToken);
        var favoriteCount = await dbContext.Favorites.CountAsync(f => f.UserId == userId, cancellationToken);
        var reviewCount = await dbContext.Reviews.CountAsync(r => r.UserId == userId, cancellationToken);

        return Result.Success(new ProfileSummaryDto(
            user.Id,
            user.FirstName,
            user.LastName,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            user.PhoneNumber,
            user.CreatedAt,
            roles.ToList(),
            totalOrders,
            totalSpent,
            addressCount,
            favoriteCount,
            reviewCount));
    }

    public async Task<Result<AuthResponse>> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result.Failure<AuthResponse>(Error.NotFound("USER_NOT_FOUND", "Kullanıcı bulunamadı."));

        var newUserName = request.UserName.Trim();
        if (!string.Equals(user.UserName, newUserName, StringComparison.OrdinalIgnoreCase))
        {
            var existingByName = await userManager.FindByNameAsync(newUserName);
            if (existingByName is not null && existingByName.Id != user.Id)
            {
                return Result.Failure<AuthResponse>(
                    Error.Conflict("USERNAME_EXISTS", "Bu kullanıcı adı başka bir kullanıcı tarafından kullanılıyor."));
            }

            var setUserNameResult = await userManager.SetUserNameAsync(user, newUserName);
            if (!setUserNameResult.Succeeded)
            {
                var err = string.Join(" ", setUserNameResult.Errors.Select(e => e.Description));
                return Result.Failure<AuthResponse>(Error.Validation("USERNAME_UPDATE_FAILED", err));
            }
        }

        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        var updateRes = await userManager.UpdateAsync(user);
        if (!updateRes.Succeeded)
        {
            var err = string.Join(" ", updateRes.Errors.Select(e => e.Description));
            return Result.Failure<AuthResponse>(Error.Validation("PROFILE_UPDATE_FAILED", err));
        }

        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, expiresAt) = tokenGenerator.GenerateAccessToken(user, roles);
        var refreshToken = tokenGenerator.GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = timeProvider.GetUtcNow().UtcDateTime
            .AddDays(_jwtSettings.RefreshTokenExpirationDays);
        await userManager.UpdateAsync(user);

        var profile = new UserProfileDto(
            user.Id,
            user.FirstName,
            user.LastName,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            roles.ToList());

        return Result.Success(new AuthResponse(accessToken, refreshToken, expiresAt, profile));
    }

    public async Task<Result> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result.Failure(Error.NotFound("USER_NOT_FOUND", "Kullanıcı bulunamadı."));

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var message = string.Join(" ", result.Errors.Select(e => e.Description));
            return Result.Failure(Error.Validation("PASSWORD_CHANGE_FAILED", message));
        }

        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;
        await userManager.UpdateAsync(user);

        return Result.Success();
    }
}