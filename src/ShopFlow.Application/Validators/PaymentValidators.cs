using FluentValidation;
using ShopFlow.Application.DTOs.Payments;

namespace ShopFlow.Application.Validators;

public sealed class ProcessPaymentRequestValidator : AbstractValidator<ProcessPaymentRequest>
{
    public ProcessPaymentRequestValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty().WithMessage("Sipariş seçilmelidir.");

        RuleFor(x => x.CardHolderName)
            .NotEmpty().WithMessage("Kart üzerindeki ad soyad zorunludur.")
            .MaximumLength(150);

        RuleFor(x => x.CardNumber)
            .NotEmpty().WithMessage("Kart numarası zorunludur.")
            .Matches(@"^\d{16}$").WithMessage("Kart numarası 16 haneli rakamlardan oluşmalıdır.");

        RuleFor(x => x.ExpireMonth)
            .NotEmpty()
            .Matches(@"^(0[1-9]|1[0-2])$").WithMessage("Son kullanma ayı 01 ile 12 arasında olmalıdır.");

        RuleFor(x => x.ExpireYear)
            .NotEmpty()
            .Matches(@"^\d{2,4}$").WithMessage("Geçerli bir son kullanma yılı giriniz.");

        RuleFor(x => x.Cvc)
            .NotEmpty()
            .Matches(@"^\d{3,4}$").WithMessage("CVC 3 veya 4 haneli olmalıdır.");
    }
}