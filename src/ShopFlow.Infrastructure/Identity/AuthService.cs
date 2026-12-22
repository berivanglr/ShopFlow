using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Auth;
using ShopFlow.Domain.Common;

namespace ShopFlow.Infrastructure.Identity;

public sealed class AuthService(
    UserManager<AppUser> userManager,
    JwtTokenGenerator tokenGenerator,
    IOptions<JwtSettings> jwtOptions,
    TimeProvider timeProvider) : IAuthService
{
    private readonly JwtSettings _jwtSettings = jwtOptions.Value;

    public async Task<Result<AuthResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await userManager.FindByEmailAsync(normalizedEmail) is not null)
        {
            return Result.Failure<AuthResponse>(
                Error.Conflict("EMAIL_ALREADY_EXISTS", "Bu e-posta adresi ile zaten bir hesap mevcut."));
        }

        var userName = request.UserName.Trim();
        if (await userManager.FindByNameAsync(userName) is not null)
        {
            return Result.Failure<AuthResponse>(
                Error.Conflict("USERNAME_ALREADY_EXISTS", "Bu kullanıcı adı zaten alınmış. Lütfen başka bir kullanıcı adı seçin."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var user = new AppUser
        {
            Id = Guid.CreateVersion7(),
            UserName = userName,
            Email = normalizedEmail,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            CreatedAt = utcNow,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var message = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return Result.Failure<AuthResponse>(Error.Validation("USER_CREATION_FAILED", message));
        }

        await userManager.AddToRoleAsync(user, AppRoles.Customer);
        return await IssueTokensAsync(user);
    }

    public async Task<Result<AuthResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            return Result.Failure<AuthResponse>(
                Error.Unauthorized("INVALID_CREDENTIALS", "E-posta adresi veya şifre hatalı."));
        }

        return await IssueTokensAsync(user);
    }

    public async Task<Result<AuthResponse>> RefreshTokenAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        var principal = tokenGenerator.GetPrincipalFromExpiredToken(request.AccessToken);
        var userIdStr = principal?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(userIdStr, out var userId))
        {
            return Result.Failure<AuthResponse>(
                Error.Unauthorized("INVALID_ACCESS_TOKEN", "Geçersiz erişim anahtarı."));
        }

        var user = await userManager.FindByIdAsync(userId.ToString());
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        if (user is null ||
            user.RefreshToken != request.RefreshToken ||
            user.RefreshTokenExpiryTime is null ||
            user.RefreshTokenExpiryTime <= utcNow)
        {
            return Result.Failure<AuthResponse>(
                Error.Unauthorized("INVALID_REFRESH_TOKEN", "Oturum süresi dolmuş veya geçersiz yenileme anahtarı."));
        }

        return await IssueTokensAsync(user);
    }

    public async Task<Result> RevokeRefreshTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result.Failure(Error.NotFound("USER_NOT_FOUND", "Kullanıcı bulunamadı."));

        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;
        await userManager.UpdateAsync(user);

        return Result.Success();
    }

    public async Task<Result<UserProfileDto>> GetCurrentUserProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result.Failure<UserProfileDto>(Error.NotFound("USER_NOT_FOUND", "Kullanıcı bulunamadı."));

        var roles = await userManager.GetRolesAsync(user);

        return Result.Success(new UserProfileDto(
            user.Id,
            user.FirstName,
            user.LastName,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            roles.ToList()));
    }

    private async Task<Result<AuthResponse>> IssueTokensAsync(AppUser user)
    {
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
}