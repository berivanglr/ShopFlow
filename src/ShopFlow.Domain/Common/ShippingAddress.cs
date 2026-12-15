using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Common;

public sealed record ShippingAddress
{
    public string RecipientName { get; private set; }
    public string PhoneNumber { get; private set; }
    public string City { get; private set; }
    public string District { get; private set; }
    public string FullAddress { get; private set; }
    public string? ZipCode { get; private set; }

    private ShippingAddress()
    {
        RecipientName = null!;
        PhoneNumber = null!;
        City = null!;
        District = null!;
        FullAddress = null!;
    }

    public ShippingAddress(
        string recipientName,
        string phoneNumber,
        string city,
        string district,
        string fullAddress,
        string? zipCode = null)
    {
        if (string.IsNullOrWhiteSpace(recipientName))
            throw new DomainException("Alıcı adı boş olamaz.", "SHIPPING_RECIPIENT_REQUIRED");

        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new DomainException("Telefon numarası boş olamaz.", "SHIPPING_PHONE_REQUIRED");

        if (string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(district))
            throw new DomainException("İl ve ilçe bilgileri boş olamaz.", "SHIPPING_CITY_DISTRICT_REQUIRED");

        if (string.IsNullOrWhiteSpace(fullAddress))
            throw new DomainException("Açık adres boş olamaz.", "SHIPPING_ADDRESS_REQUIRED");

        RecipientName = recipientName.Trim();
        PhoneNumber = phoneNumber.Trim();
        City = city.Trim();
        District = district.Trim();
        FullAddress = fullAddress.Trim();
        ZipCode = zipCode?.Trim();
    }
}