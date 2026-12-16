using FluentValidation;
using ShopFlow.Application.DTOs.Users;

namespace ShopFlow.Application.Validators;

public sealed class CreateAddressRequestValidator : AbstractValidator<CreateAddressRequest>
{
    public CreateAddressRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("Adres başlığı boş olamaz.").MaximumLength(80);
        RuleFor(x => x.RecipientName).NotEmpty().WithMessage("Alıcı adı boş olamaz.").MaximumLength(150);
        RuleFor(x => x.PhoneNumber).NotEmpty().WithMessage("Telefon numarası boş olamaz.").MaximumLength(30);
        RuleFor(x => x.City).NotEmpty().WithMessage("İl boş olamaz.").MaximumLength(100);
        RuleFor(x => x.District).NotEmpty().WithMessage("İlçe boş olamaz.").MaximumLength(100);
        RuleFor(x => x.FullAddress).NotEmpty().WithMessage("Açık adres boş olamaz.").MaximumLength(500);
        RuleFor(x => x.ZipCode).MaximumLength(20);
    }
}

public sealed class UpdateAddressRequestValidator : AbstractValidator<UpdateAddressRequest>
{
    public UpdateAddressRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("Adres başlığı boş olamaz.").MaximumLength(80);
        RuleFor(x => x.RecipientName).NotEmpty().WithMessage("Alıcı adı boş olamaz.").MaximumLength(150);
        RuleFor(x => x.PhoneNumber).NotEmpty().WithMessage("Telefon numarası boş olamaz.").MaximumLength(30);
        RuleFor(x => x.City).NotEmpty().WithMessage("İl boş olamaz.").MaximumLength(100);
        RuleFor(x => x.District).NotEmpty().WithMessage("İlçe boş olamaz.").MaximumLength(100);
        RuleFor(x => x.FullAddress).NotEmpty().WithMessage("Açık adres boş olamaz.").MaximumLength(500);
        RuleFor(x => x.ZipCode).MaximumLength(20);
    }
}