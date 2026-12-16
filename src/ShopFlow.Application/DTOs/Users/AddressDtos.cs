namespace ShopFlow.Application.DTOs.Users;

public sealed record CreateAddressRequest(
    string Title,
    string RecipientName,
    string PhoneNumber,
    string City,
    string District,
    string FullAddress,
    string? ZipCode = null,
    bool IsDefault = false);

public sealed record UpdateAddressRequest(
    string Title,
    string RecipientName,
    string PhoneNumber,
    string City,
    string District,
    string FullAddress,
    string? ZipCode = null,
    bool IsDefault = false);

public sealed record AddressDto(
    Guid Id,
    string Title,
    string RecipientName,
    string PhoneNumber,
    string City,
    string District,
    string FullAddress,
    string? ZipCode,
    bool IsDefault);