using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;
using ShopFlow.Domain.Common;

namespace ShopFlow.Api.Controllers;

public sealed class ProductsController(
    IProductService productService,
    ICurrentUserService currentUserService) : ApiControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetPaged(
        [FromQuery] ProductFilterQuery query,
        CancellationToken cancellationToken)
    {
        var canSeeInactive = currentUserService.IsInRole(AppRoles.Admin) ||
                             currentUserService.IsInRole(AppRoles.Manager);

        var safeQuery = canSeeInactive
            ? query
            : query with { IncludeInactive = false };

        return HandleResult(await productService.GetPagedAsync(safeQuery, cancellationToken));
    }

    [HttpGet("{slug}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var canSeeInactive = currentUserService.IsInRole(AppRoles.Admin) ||
                             currentUserService.IsInRole(AppRoles.Manager);

        return HandleResult(await productService.GetBySlugAsync(slug, canSeeInactive, cancellationToken));
    }

    [HttpGet("id/{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => HandleResult(await productService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductRequest request,
        [FromServices] IValidator<CreateProductRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<ProductDetailDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await productService.CreateAsync(request, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateProductRequest request,
        [FromServices] IValidator<UpdateProductRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<ProductDetailDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await productService.UpdateAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        => HandleResult(await productService.DeleteAsync(id, cancellationToken));

    [HttpPost("{id:guid}/images")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage(
        Guid id,
        IFormFile file,
        [FromForm] string? altText = null,
        [FromForm] bool isMain = false,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
            return HandleResult(Result.Failure<ProductImageDto>(Error.Validation("EMPTY_FILE", "Lütfen geçerli bir görsel dosyası seçin.")));

        await using var stream = file.OpenReadStream();
        return HandleResult(await productService.UploadImageAsync(
            id,
            stream,
            file.FileName,
            file.Length,
            altText,
            isMain,
            cancellationToken));
    }

    [HttpPost("{id:guid}/images/url")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> AddImageByUrl(
        Guid id,
        [FromBody] AddProductImageUrlRequest request,
        [FromServices] IValidator<AddProductImageUrlRequest> validator,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<ProductImageDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await productService.AddImageByUrlAsync(id, request, cancellationToken));
    }

    [HttpPatch("{id:guid}/images/{imageId:guid}/main")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> SetMainImage(Guid id, Guid imageId, CancellationToken cancellationToken)
        => HandleResult(await productService.SetMainImageAsync(id, imageId, cancellationToken));
}