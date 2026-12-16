using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Abstractions.Services;

namespace ShopFlow.Api.Controllers;

[Authorize]
public sealed class FavoritesController(
    IFavoriteService favoriteService,
    ICurrentUserService currentUserService) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMyFavorites(CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();
        return HandleResult(await favoriteService.GetMyFavoritesAsync(currentUserService.UserId.Value, cancellationToken));
    }

    [HttpGet("ids")]
    public async Task<IActionResult> GetMyFavoriteIds(CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();
        return HandleResult(await favoriteService.GetMyFavoriteIdsAsync(currentUserService.UserId.Value, cancellationToken));
    }

    [HttpPost("{productId:guid}/toggle")]
    public async Task<IActionResult> Toggle(Guid productId, CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null) return Unauthorized();
        return HandleResult(await favoriteService.ToggleAsync(currentUserService.UserId.Value, productId, cancellationToken));
    }
}