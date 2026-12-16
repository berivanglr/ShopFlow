using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Abstractions.Services;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Catalog;
using ShopFlow.Domain.Common;

namespace ShopFlow.Api.Controllers;

public sealed class ReviewsController(
    IReviewService reviewService,
    ICurrentUserService currentUserService) : ApiControllerBase
{
    private bool IsAdminOrManager =>
        currentUserService.IsInRole(AppRoles.Admin) ||
        currentUserService.IsInRole(AppRoles.Manager);

    [HttpGet("product/{productId:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetByProduct(
        Guid productId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
        => HandleResult(await reviewService.GetProductReviewsAsync(productId, pageNumber, pageSize, cancellationToken));

    [HttpGet("my")]
    [Authorize]
    public async Task<IActionResult> GetMyReviews(CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();
        return HandleResult(await reviewService.GetMyReviewsAsync(currentUserService.UserId.Value, cancellationToken));
    }

    [HttpPost("product/{productId:guid}")]
    [Authorize]
    public async Task<IActionResult> Create(
        Guid productId,
        [FromBody] CreateReviewRequest request,
        [FromServices] IValidator<CreateReviewRequest> validator,
        CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure<ReviewDto>(
                Error.Validation("VALIDATION_ERROR", string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)))));
        }

        return HandleResult(await reviewService.CreateAsync(productId, currentUserService.UserId.Value, request, cancellationToken));
    }

    [HttpGet("pending")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> GetPending(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => HandleResult(await reviewService.GetPendingReviewsAsync(pageNumber, pageSize, cancellationToken));

    [HttpPatch("{id:guid}/approve")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager}")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
        => HandleResult(await reviewService.ApproveAsync(id, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();
        return HandleResult(await reviewService.DeleteAsync(id, currentUserService.UserId.Value, IsAdminOrManager, cancellationToken));
    }
}