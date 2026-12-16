using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using ShopFlow.Application.DTOs.Cart;

namespace ShopFlow.Web.Services;

public sealed class CartStateService(
    ProtectedLocalStorage localStorage,
    AuthenticationStateProvider authStateProvider,
    ShopFlowApiClient apiClient)
{
    private const string GuestIdKey = "shopflow_guest_id";

    private Dictionary<Guid, int> _productQuantities = [];
    private HashSet<Guid> _favoriteIds = [];

    public int ItemCount { get; private set; }
    public event Action? OnChange;

    public int GetQuantity(Guid productId)
        => _productQuantities.TryGetValue(productId, out var qty) ? qty : 0;

    public bool IsFavorited(Guid productId)
        => _favoriteIds.Contains(productId);

    public async Task<string?> GetOrCreateGuestIdAsync()
    {
        var authState = await authStateProvider.GetAuthenticationStateAsync();
        if (authState.User.Identity?.IsAuthenticated == true)
            return null;

        try
        {
            var stored = await localStorage.GetAsync<string>(GuestIdKey);
            if (stored.Success && !string.IsNullOrWhiteSpace(stored.Value))
                return stored.Value;

            var newGuestId = Guid.NewGuid().ToString("N");
            await localStorage.SetAsync(GuestIdKey, newGuestId);
            return newGuestId;
        }
        catch
        {
            return null;
        }
    }

    public async Task<string?> GetExistingGuestIdAsync()
    {
        try
        {
            var stored = await localStorage.GetAsync<string>(GuestIdKey);
            return stored.Success ? stored.Value : null;
        }
        catch
        {
            return null;
        }
    }

    public async Task ClearGuestIdAsync()
    {
        try
        {
            await localStorage.DeleteAsync(GuestIdKey);
        }
        catch
        {
            // Ignore
        }
    }

    public async Task RefreshCartCountAsync()
    {
        var authState = await authStateProvider.GetAuthenticationStateAsync();
        var accessToken = authState.User.FindFirst("access_token")?.Value;
        var isAuth = authState.User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(accessToken);

        if (isAuth)
        {
            var favRes = await apiClient.GetMyFavoriteIdsAsync();
            if (favRes.IsSuccess)
                _favoriteIds = favRes.Value.ToHashSet();

            var existingGuestId = await GetExistingGuestIdAsync();
            if (!string.IsNullOrWhiteSpace(existingGuestId))
            {
                var merged = await apiClient.MergeCartAsync(existingGuestId, accessToken!);
                await ClearGuestIdAsync();
                if (merged.IsSuccess)
                {
                    SyncFromCart(merged.Value);
                    return;
                }
            }
        }
        else
        {
            _favoriteIds.Clear();
        }

        var guestId = await GetOrCreateGuestIdAsync();
        var result = await apiClient.GetCartAsync(guestId);
        if (result.IsSuccess)
            SyncFromCart(result.Value);
    }

    public void SyncFromCart(CartDto cart)
    {
        ItemCount = cart.TotalItemCount;
        _productQuantities = cart.Items.ToDictionary(i => i.ProductId, i => i.Quantity);
        OnChange?.Invoke();
    }

    public void UpdateCount(int count)
    {
        ItemCount = count;
        if (count == 0)
            _productQuantities.Clear();
        OnChange?.Invoke();
    }

    public void SetFavorite(Guid productId, bool isFavorited)
    {
        if (isFavorited) _favoriteIds.Add(productId);
        else _favoriteIds.Remove(productId);

        OnChange?.Invoke();
    }
}