using ShopFlow.Application.Abstractions.Persistence;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Users;
using ShopFlow.Domain.Entities;

namespace ShopFlow.Application.Services;

public sealed class AddressService(
    IAddressRepository addressRepository,
    IUnitOfWork unitOfWork) : IAddressService
{
    public async Task<Result<IReadOnlyList<AddressDto>>> GetMyAddressesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var addresses = await addressRepository.GetByUserIdAsync(userId, cancellationToken);
        var dtos = addresses
            .OrderByDescending(a => a.IsDefault)
            .ThenByDescending(a => a.CreatedAt)
            .Select(MapToDto)
            .ToList();

        return Result.Success<IReadOnlyList<AddressDto>>(dtos);
    }

    public async Task<Result<AddressDto>> CreateAsync(
        Guid userId,
        CreateAddressRequest request,
        CancellationToken cancellationToken = default)
    {
        var existingAddresses = await addressRepository.GetByUserIdAsync(userId, cancellationToken);
        var shouldBeDefault = request.IsDefault || existingAddresses.Count == 0;

        if (shouldBeDefault)
        {
            foreach (var existing in existingAddresses)
                existing.UnsetDefault();
        }

        var address = new Address(
            userId,
            request.Title,
            request.RecipientName,
            request.PhoneNumber,
            request.City,
            request.District,
            request.FullAddress,
            request.ZipCode,
            shouldBeDefault);

        await addressRepository.AddAsync(address, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(MapToDto(address));
    }

    public async Task<Result<AddressDto>> UpdateAsync(
        Guid userId,
        Guid addressId,
        UpdateAddressRequest request,
        CancellationToken cancellationToken = default)
    {
        var address = await addressRepository.GetByIdForUserAsync(addressId, userId, cancellationToken);
        if (address is null)
            return Result.Failure<AddressDto>(Error.NotFound("ADDRESS_NOT_FOUND", "Adres bulunamadı."));

        address.Update(
            request.Title,
            request.RecipientName,
            request.PhoneNumber,
            request.City,
            request.District,
            request.FullAddress,
            request.ZipCode);

        if (request.IsDefault && !address.IsDefault)
        {
            var allAddresses = await addressRepository.GetByUserIdAsync(userId, cancellationToken);
            foreach (var item in allAddresses)
                item.UnsetDefault();

            address.SetDefault();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(MapToDto(address));
    }

    public async Task<Result> SetDefaultAsync(
        Guid userId,
        Guid addressId,
        CancellationToken cancellationToken = default)
    {
        var addresses = await addressRepository.GetByUserIdAsync(userId, cancellationToken);
        var target = addresses.FirstOrDefault(a => a.Id == addressId);

        if (target is null)
            return Result.Failure(Error.NotFound("ADDRESS_NOT_FOUND", "Adres bulunamadı."));

        foreach (var address in addresses)
            address.UnsetDefault();

        target.SetDefault();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result> DeleteAsync(
        Guid userId,
        Guid addressId,
        CancellationToken cancellationToken = default)
    {
        var address = await addressRepository.GetByIdForUserAsync(addressId, userId, cancellationToken);
        if (address is null)
            return Result.Failure(Error.NotFound("ADDRESS_NOT_FOUND", "Adres bulunamadı."));

        addressRepository.Remove(address);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static AddressDto MapToDto(Address address)
        => new(
            address.Id,
            address.Title,
            address.RecipientName,
            address.PhoneNumber,
            address.City,
            address.District,
            address.FullAddress,
            address.ZipCode,
            address.IsDefault);
}