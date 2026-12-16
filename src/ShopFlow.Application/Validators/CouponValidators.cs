using FluentValidation;
using ShopFlow.Application.DTOs.Marketing;
using ShopFlow.Domain.Enums;

namespace ShopFlow.Application.Validators;

public sealed class CreateCouponRequestValidator : AbstractValidator<CreateCouponRequest>
{
    public CreateCouponRequestValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Kupon kodu boş olamaz.")
            .MaximumLength(50).WithMessage("Kupon kodu en fazla 50 karakter olabilir.");

        RuleFor(x => x.DiscountValue)
            .GreaterThan(0).WithMessage("İndirim değeri sıfırdan büyük olmalıdır.");

        RuleFor(x => x.DiscountValue)
            .LessThanOrEqualTo(100).WithMessage("Yüzdelik indirim %100'den büyük olamaz.")
            .When(x => x.DiscountType == DiscountType.Percentage);

        RuleFor(x => x.MaxUsageCount)
            .GreaterThan(0).WithMessage("Maksimum kullanım sayısı en az 1 olmalıdır.");

        RuleFor(x => x.ExpiresAt)
            .GreaterThan(DateTime.UtcNow).WithMessage("Son kullanma tarihi gelecekte olmalıdır.");

        RuleFor(x => x.MinCartAmount)
            .GreaterThanOrEqualTo(0).WithMessage("Minimum sepet tutarı negatif olamaz.")
            .When(x => x.MinCartAmount.HasValue);
    }
}

public sealed class ValidateCouponRequestValidator : AbstractValidator<ValidateCouponRequest>
{
    public ValidateCouponRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage("Kupon kodu boş olamaz.");
        RuleFor(x => x.CartSubTotal).GreaterThan(0).WithMessage("Sepet tutarı sıfırdan büyük olmalıdır.");
    }
}