namespace ShopFlow.Application.DTOs.Catalog;

public sealed record ToggleFavoriteResponse(Guid ProductId, bool IsFavorited);