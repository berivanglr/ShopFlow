using FluentValidation;
using ShopFlow.Application.DTOs.Catalog;

namespace ShopFlow.Application.Validators;

public sealed class AdjustStockRequestValidator : AbstractValidator<AdjustStockRequest>
{
    public AdjustStockRequestValidator()
    {
        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(0).WithMessage("Miktar negatif olamaz.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Stok hareketi açıklaması zorunludur.")
            .MaximumLength(300).WithMessage("Açıklama en fazla 300 karakter olabilir.");
    }
}

public sealed class UpdateStockThresholdRequestValidator : AbstractValidator<UpdateStockThresholdRequest>
{
    public UpdateStockThresholdRequestValidator()
    {
        RuleFor(x => x.CriticalThreshold)
            .GreaterThanOrEqualTo(0).WithMessage("Kritik stok eşiği negatif olamaz.");
    }
}