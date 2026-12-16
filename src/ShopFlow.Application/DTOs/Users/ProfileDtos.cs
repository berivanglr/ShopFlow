namespace ShopFlow.Application.DTOs.Users;

public sealed record ProfileSummaryDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    DateTime CreatedAt,
    IReadOnlyList<string> Roles,
    int TotalOrders,
    decimal TotalSpent,
    int AddressCount,
    int FavoriteCount,
    int ReviewCount);

public sealed record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string? PhoneNumber);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword,
    string ConfirmNewPassword);