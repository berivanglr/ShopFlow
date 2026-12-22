using FluentValidation;
using ShopFlow.Application.DTOs.Catalog;

namespace ShopFlow.Application.Validators;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Kategori seçilmelidir.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Ürün adı boş olamaz.")
            .MaximumLength(200).WithMessage("Ürün adı en fazla 200 karakter olabilir.");

        RuleFor(x => x.Slug)
            .MaximumLength(220).WithMessage("Slug en fazla 220 karakter olabilir.");

        RuleFor(x => x.Sku)
            .NotEmpty().WithMessage("SKU (Stok Kodu) boş olamaz.")
            .MaximumLength(64).WithMessage("SKU en fazla 64 karakter olabilir.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Ürün fiyatı sıfırdan büyük olmalıdır.");

        RuleFor(x => x.DiscountPrice)
            .GreaterThan(0).WithMessage("İndirimli fiyat sıfırdan büyük olmalıdır.")
            .LessThan(x => x.Price).WithMessage("İndirimli fiyat normal fiyattan küçük olmalıdır.")
            .When(x => x.DiscountPrice.HasValue);

        RuleFor(x => x.TaxRate)
            .InclusiveBetween(0, 100).WithMessage("KDV oranı 0 ile 100 arasında olmalıdır.");

        RuleFor(x => x.InitialStock)
            .GreaterThanOrEqualTo(0).WithMessage("Başlangıç stoku negatif olamaz.");

        RuleFor(x => x.CriticalThreshold)
            .GreaterThanOrEqualTo(0).WithMessage("Kritik stok eşiği negatif olamaz.");
    }
}

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Kategori seçilmelidir.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Ürün adı boş olamaz.")
            .MaximumLength(200).WithMessage("Ürün adı en fazla 200 karakter olabilir.");

        RuleFor(x => x.Slug)
            .MaximumLength(220).WithMessage("Slug en fazla 220 karakter olabilir.");

        RuleFor(x => x.Sku)
            .NotEmpty().WithMessage("SKU (Stok Kodu) boş olamaz.")
            .MaximumLength(64).WithMessage("SKU en fazla 64 karakter olabilir.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Ürün fiyatı sıfırdan büyük olmalıdır.");

        RuleFor(x => x.DiscountPrice)
            .GreaterThan(0).WithMessage("İndirimli fiyat sıfırdan büyük olmalıdır.")
            .LessThan(x => x.Price).WithMessage("İndirimli fiyat normal fiyattan küçük olmalıdır.")
            .When(x => x.DiscountPrice.HasValue);

        RuleFor(x => x.TaxRate)
            .InclusiveBetween(0, 100).WithMessage("KDV oranı 0 ile 100 arasında olmalıdır.");
    }
}

public sealed class AddProductImageUrlRequestValidator : AbstractValidator<AddProductImageUrlRequest>
{
    public AddProductImageUrlRequestValidator()
    {
        RuleFor(x => x.ImageUrl)
            .NotEmpty().WithMessage("Görsel URL adresi boş olamaz.")
            .MaximumLength(500).WithMessage("Görsel URL en fazla 500 karakter olabilir.")
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                         (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .WithMessage("Geçerli bir http:// veya https:// görsel adresi giriniz.");
    }
}