using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace ShopFlow.Web.Services;

public sealed class CartStateService(
    ProtectedLocalStorage localStorage,
    AuthenticationStateProvider authStateProvider,
    ShopFlowApiClient apiClient)
{
    private const string GuestIdKey = "shopflow_guest_id";

    public int ItemCount { get; private set; }
    public event Action? OnChange;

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

        if (authState.User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(accessToken))
        {
            var existingGuestId = await GetExistingGuestIdAsync();
            if (!string.IsNullOrWhiteSpace(existingGuestId))
            {
                var merged = await apiClient.MergeCartAsync(existingGuestId, accessToken);
                await ClearGuestIdAsync();
                if (merged.IsSuccess)
                {
                    ItemCount = merged.Value.TotalItemCount;
                    OnChange?.Invoke();
                    return;
                }
            }
        }

        var guestId = await GetOrCreateGuestIdAsync();
        var result = await apiClient.GetCartAsync(guestId);
        if (result.IsSuccess)
        {
            ItemCount = result.Value.TotalItemCount;
            OnChange?.Invoke();
        }
    }

    public void UpdateCount(int count)
    {
        ItemCount = count;
        OnChange?.Invoke();
    }
}