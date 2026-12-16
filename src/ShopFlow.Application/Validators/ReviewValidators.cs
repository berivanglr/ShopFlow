using FluentValidation;
using ShopFlow.Application.DTOs.Catalog;

namespace ShopFlow.Application.Validators;

public sealed class CreateReviewRequestValidator : AbstractValidator<CreateReviewRequest>
{
    public CreateReviewRequestValidator()
    {
        RuleFor(x => x.Rating)
            .InclusiveBetween(1, 5).WithMessage("Puan 1 ile 5 arasında olmalıdır.");

        RuleFor(x => x.Comment)
            .NotEmpty().WithMessage("Yorum metni boş olamaz.")
            .MinimumLength(5).WithMessage("Yorum en az 5 karakter olmalıdır.")
            .MaximumLength(2000).WithMessage("Yorum en fazla 2000 karakter olabilir.");
    }
}