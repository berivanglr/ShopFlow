using FluentValidation;
using ShopFlow.Application.DTOs.Catalog;

namespace ShopFlow.Application.Validators;

public sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Kategori adı boş olamaz.")
            .MaximumLength(150).WithMessage("Kategori adı en fazla 150 karakter olabilir.");

        RuleFor(x => x.Slug)
            .MaximumLength(180).WithMessage("Slug en fazla 180 karakter olabilir.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Açıklama en fazla 1000 karakter olabilir.");
    }
}

public sealed class UpdateCategoryRequestValidator : AbstractValidator<UpdateCategoryRequest>
{
    public UpdateCategoryRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Kategori adı boş olamaz.")
            .MaximumLength(150).WithMessage("Kategori adı en fazla 150 karakter olabilir.");

        RuleFor(x => x.Slug)
            .MaximumLength(180).WithMessage("Slug en fazla 180 karakter olabilir.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Açıklama en fazla 1000 karakter olabilir.");
    }
}