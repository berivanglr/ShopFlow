using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Users;

namespace ShopFlow.Application.Abstractions.Services;

public interface IAddressService
{
    Task<Result<IReadOnlyList<AddressDto>>> GetMyAddressesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result<AddressDto>> CreateAsync(Guid userId, CreateAddressRequest request, CancellationToken cancellationToken = default);
    Task<Result<AddressDto>> UpdateAsync(Guid userId, Guid addressId, UpdateAddressRequest request, CancellationToken cancellationToken = default);
    Task<Result> SetDefaultAsync(Guid userId, Guid addressId, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid userId, Guid addressId, CancellationToken cancellationToken = default);
}