using System.Diagnostics.CodeAnalysis;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class Address : BaseEntity
{
    public Guid UserId { get; private set; }
    public string Title { get; private set; }
    public string RecipientName { get; private set; }
    public string PhoneNumber { get; private set; }
    public string City { get; private set; }
    public string District { get; private set; }
    public string FullAddress { get; private set; }
    public string? ZipCode { get; private set; }
    public bool IsDefault { get; private set; }

    private Address()
    {
        Title = null!;
        RecipientName = null!;
        PhoneNumber = null!;
        City = null!;
        District = null!;
        FullAddress = null!;
    }

    public Address(
        Guid userId,
        string title,
        string recipientName,
        string phoneNumber,
        string city,
        string district,
        string fullAddress,
        string? zipCode = null,
        bool isDefault = false)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Geçerli bir kullanıcı ID belirtilmelidir.", "INVALID_USER_ID");

        UserId = userId;
        Update(title, recipientName, phoneNumber, city, district, fullAddress, zipCode);
        IsDefault = isDefault;
    }

    [MemberNotNull(
        nameof(Title),
        nameof(RecipientName),
        nameof(PhoneNumber),
        nameof(City),
        nameof(District),
        nameof(FullAddress))]
    public void Update(
        string title,
        string recipientName,
        string phoneNumber,
        string city,
        string district,
        string fullAddress,
        string? zipCode = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Adres başlığı boş olamaz (Örn: Ev, İş).", "ADDRESS_TITLE_REQUIRED");

        if (string.IsNullOrWhiteSpace(recipientName))
            throw new DomainException("Alıcı adı boş olamaz.", "ADDRESS_RECIPIENT_REQUIRED");

        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new DomainException("Telefon numarası boş olamaz.", "ADDRESS_PHONE_REQUIRED");

        if (string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(district))
            throw new DomainException("İl ve ilçe boş olamaz.", "ADDRESS_CITY_DISTRICT_REQUIRED");

        if (string.IsNullOrWhiteSpace(fullAddress))
            throw new DomainException("Açık adres boş olamaz.", "ADDRESS_FULL_REQUIRED");

        Title = title.Trim();
        RecipientName = recipientName.Trim();
        PhoneNumber = phoneNumber.Trim();
        City = city.Trim();
        District = district.Trim();
        FullAddress = fullAddress.Trim();
        ZipCode = zipCode?.Trim();
    }

    public void SetDefault() => IsDefault = true;
    public void UnsetDefault() => IsDefault = false;

    // Sipariş anında Address entity'sini Value Object snapshot'a dönüştürür
    public ShippingAddress ToShippingAddress()
        => new(RecipientName, PhoneNumber, City, District, FullAddress, ZipCode);
}