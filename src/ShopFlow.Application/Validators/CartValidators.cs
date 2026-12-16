using FluentValidation;
using ShopFlow.Application.DTOs.Cart;

namespace ShopFlow.Application.Validators;

public sealed class AddToCartRequestValidator : AbstractValidator<AddToCartRequest>
{
    public AddToCartRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty().WithMessage("Geçerli bir ürün seçilmelidir.");
        RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("Eklenecek adet en az 1 olmalıdır.")
            .LessThanOrEqualTo(100).WithMessage("Tek seferde en fazla 100 adet eklenebilir.");
    }
}

public sealed class UpdateCartItemRequestValidator : AbstractValidator<UpdateCartItemRequest>
{
    public UpdateCartItemRequestValidator()
    {
        RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0).WithMessage("Adet negatif olamaz.")
            .LessThanOrEqualTo(100).WithMessage("En fazla 100 adet seçilebilir.");
    }
}

public sealed class MergeCartRequestValidator : AbstractValidator<MergeCartRequest>
{
    public MergeCartRequestValidator()
    {
        RuleFor(x => x.GuestId).NotEmpty().WithMessage("Misafir sepet kimliği boş olamaz.");
    }
}