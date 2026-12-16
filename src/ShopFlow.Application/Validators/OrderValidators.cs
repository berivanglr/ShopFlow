using FluentValidation;
using ShopFlow.Application.DTOs.Orders;

namespace ShopFlow.Application.Validators;

public sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(x => x.AddressId).NotEmpty().WithMessage("Teslimat adresi seçilmelidir.");
    }
}

public sealed class CancelOrderRequestValidator : AbstractValidator<CancelOrderRequest>
{
    public CancelOrderRequestValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("İptal nedeni belirtilmelidir.")
            .MaximumLength(500).WithMessage("İptal nedeni en fazla 500 karakter olabilir.");
    }
}

public sealed class ShipOrderRequestValidator : AbstractValidator<ShipOrderRequest>
{
    public ShipOrderRequestValidator()
    {
        RuleFor(x => x.CargoCompany)
            .NotEmpty().WithMessage("Kargo firması adı zorunludur.")
            .MaximumLength(100);

        RuleFor(x => x.TrackingNumber)
            .NotEmpty().WithMessage("Kargo takip numarası zorunludur.")
            .MaximumLength(100);
    }
}