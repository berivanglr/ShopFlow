using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using ShopFlow.Application.Common.Models;
using ShopFlow.Application.DTOs.Auth;
using ShopFlow.Application.DTOs.Cart;
using ShopFlow.Application.DTOs.Catalog;
using ShopFlow.Application.DTOs.Marketing;
using ShopFlow.Application.DTOs.Orders;
using ShopFlow.Application.DTOs.Payments;
using ShopFlow.Application.DTOs.Reports;
using ShopFlow.Application.DTOs.Users;

namespace ShopFlow.Web.Services;

public sealed class ShopFlowApiClient(
    HttpClient httpClient,
    AuthenticationStateProvider authStateProvider,
    IHttpContextAccessor httpContextAccessor,
    IConfiguration configuration)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // AUTH & PROFILE
    public Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
        => SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/login", request, includeAuth: false, ct: ct);

    public Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
        => SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/register", request, includeAuth: false, ct: ct);

    public Task<Result> LogoutApiAsync(CancellationToken ct = default)
        => SendEmptyAsync(HttpMethod.Post, "api/auth/logout", includeAuth: true, ct: ct);

    public Task<Result<ProfileSummaryDto>> GetProfileSummaryAsync(CancellationToken ct = default)
        => SendAsync<ProfileSummaryDto>(HttpMethod.Get, "api/profile/summary", includeAuth: true, ct: ct);

    public Task<Result<AuthResponse>> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken ct = default)
        => SendAsync<AuthResponse>(HttpMethod.Put, "api/profile", request, includeAuth: true, ct: ct);

    public Task<Result> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default)
        => SendEmptyAsync(HttpMethod.Post, "api/profile/change-password", request, includeAuth: true, ct: ct);

    // CATEGORIES
    public Task<Result<IReadOnlyList<CategoryTreeDto>>> GetCategoryTreeAsync(CancellationToken ct = default)
        => SendAsync<IReadOnlyList<CategoryTreeDto>>(HttpMethod.Get, "api/categories", includeAuth: false, ct: ct);

    public Task<Result<IReadOnlyList<CategoryDto>>> GetCategoriesFlatAsync(CancellationToken ct = default)
        => SendAsync<IReadOnlyList<CategoryDto>>(HttpMethod.Get, "api/categories/flat", includeAuth: false, ct: ct);

    public Task<Result<CategoryDto>> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default)
        => SendAsync<CategoryDto>(HttpMethod.Post, "api/categories", request, includeAuth: true, ct: ct);

    public Task<Result> DeleteCategoryAsync(Guid id, CancellationToken ct = default)
        => SendEmptyAsync(HttpMethod.Delete, $"api/categories/{id}", includeAuth: true, ct: ct);

    // PRODUCTS
    public Task<Result<PagedResult<ProductSummaryDto>>> GetProductsAsync(ProductFilterQuery query, bool includeAuth = false, CancellationToken ct = default)
    {
        var qs = new List<string>
        {
            $"pageNumber={query.PageNumber}",
            $"pageSize={query.PageSize}",
            $"sortBy={Uri.EscapeDataString(query.SortBy)}",
            $"inStockOnly={query.InStockOnly}",
            $"includeInactive={query.IncludeInactive}"
        };

        if (!string.IsNullOrWhiteSpace(query.Search))
            qs.Add($"search={Uri.EscapeDataString(query.Search)}");
        if (!string.IsNullOrWhiteSpace(query.CategorySlug))
            qs.Add($"categorySlug={Uri.EscapeDataString(query.CategorySlug)}");
        if (query.MinPrice.HasValue)
            qs.Add($"minPrice={query.MinPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        if (query.MaxPrice.HasValue)
            qs.Add($"maxPrice={query.MaxPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");

        return SendAsync<PagedResult<ProductSummaryDto>>(
            HttpMethod.Get,
            $"api/products?{string.Join("&", qs)}",
            includeAuth: includeAuth,
            ct: ct);
    }

    public Task<Result<ProductDetailDto>> GetProductBySlugAsync(string slug, CancellationToken ct = default)
        => SendAsync<ProductDetailDto>(HttpMethod.Get, $"api/products/{Uri.EscapeDataString(slug)}", includeAuth: false, ct: ct);

    public Task<Result<ProductDetailDto>> GetProductByIdAsync(Guid id, CancellationToken ct = default)
        => SendAsync<ProductDetailDto>(HttpMethod.Get, $"api/products/id/{id}", includeAuth: true, ct: ct);

    public Task<Result<ProductDetailDto>> CreateProductAsync(CreateProductRequest request, CancellationToken ct = default)
        => SendAsync<ProductDetailDto>(HttpMethod.Post, "api/products", request, includeAuth: true, ct: ct);

    public Task<Result> DeleteProductAsync(Guid id, CancellationToken ct = default)
        => SendEmptyAsync(HttpMethod.Delete, $"api/products/{id}", includeAuth: true, ct: ct);

    public async Task<Result<ProductImageDto>> UploadProductImageAsync(
        Guid productId,
        Stream stream,
        string fileName,
        string contentType,
        string? altText,
        bool isMain,
        CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        using var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(contentType) ? "image/jpeg" : contentType);
        form.Add(fileContent, "file", fileName);
        if (!string.IsNullOrWhiteSpace(altText))
            form.Add(new StringContent(altText), "altText");
        form.Add(new StringContent(isMain.ToString().ToLowerInvariant()), "isMain");

        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/products/{productId}/images") { Content = form };
        await AttachBearerTokenAsync(request);

        using var response = await httpClient.SendAsync(request, ct);
        return await ParseResponseAsync<ProductImageDto>(response, ct);
    }

    public Task<Result<ProductImageDto>> AddProductImageByUrlAsync(Guid productId, AddProductImageUrlRequest request, CancellationToken ct = default)
        => SendAsync<ProductImageDto>(HttpMethod.Post, $"api/products/{productId}/images/url", request, includeAuth: true, ct: ct);

    public Task<Result> SetMainProductImageAsync(Guid productId, Guid imageId, CancellationToken ct = default)
        => SendEmptyAsync(HttpMethod.Patch, $"api/products/{productId}/images/{imageId}/main", includeAuth: true, ct: ct);

    // FAVORITES
    public Task<Result<IReadOnlyList<ProductSummaryDto>>> GetMyFavoritesAsync(CancellationToken ct = default)
        => SendAsync<IReadOnlyList<ProductSummaryDto>>(HttpMethod.Get, "api/favorites", includeAuth: true, ct: ct);

    public Task<Result<IReadOnlyList<Guid>>> GetMyFavoriteIdsAsync(CancellationToken ct = default)
        => SendAsync<IReadOnlyList<Guid>>(HttpMethod.Get, "api/favorites/ids", includeAuth: true, ct: ct);

    public Task<Result<ToggleFavoriteResponse>> ToggleFavoriteAsync(Guid productId, CancellationToken ct = default)
        => SendAsync<ToggleFavoriteResponse>(HttpMethod.Post, $"api/favorites/{productId}/toggle", includeAuth: true, ct: ct);

    // STOCK
    public Task<Result<IReadOnlyList<LowStockAlertDto>>> GetLowStockAlertsAsync(CancellationToken ct = default)
        => SendAsync<IReadOnlyList<LowStockAlertDto>>(HttpMethod.Get, "api/stock/low-stock", includeAuth: true, ct: ct);

    public Task<Result<InventoryDetailDto>> GetInventoryByProductAsync(Guid productId, CancellationToken ct = default)
        => SendAsync<InventoryDetailDto>(HttpMethod.Get, $"api/stock/product/{productId}", includeAuth: true, ct: ct);

    public Task<Result<InventoryDetailDto>> AddStockAsync(Guid productId, AdjustStockRequest request, CancellationToken ct = default)
        => SendAsync<InventoryDetailDto>(HttpMethod.Post, $"api/stock/product/{productId}/add", request, includeAuth: true, ct: ct);

    // REVIEWS
    public Task<Result<ProductReviewsSummaryDto>> GetProductReviewsAsync(Guid productId, int pageNumber = 1, CancellationToken ct = default)
        => SendAsync<ProductReviewsSummaryDto>(HttpMethod.Get, $"api/reviews/product/{productId}?pageNumber={pageNumber}&pageSize=10", includeAuth: false, ct: ct);

    public Task<Result<IReadOnlyList<MyReviewDto>>> GetMyReviewsAsync(CancellationToken ct = default)
        => SendAsync<IReadOnlyList<MyReviewDto>>(HttpMethod.Get, "api/reviews/my", includeAuth: true, ct: ct);

    public Task<Result<ReviewDto>> CreateReviewAsync(Guid productId, CreateReviewRequest request, CancellationToken ct = default)
        => SendAsync<ReviewDto>(HttpMethod.Post, $"api/reviews/product/{productId}", request, includeAuth: true, ct: ct);

    public Task<Result<PagedResult<ReviewDto>>> GetPendingReviewsAsync(CancellationToken ct = default)
        => SendAsync<PagedResult<ReviewDto>>(HttpMethod.Get, "api/reviews/pending", includeAuth: true, ct: ct);

    public Task<Result<ReviewDto>> ApproveReviewAsync(Guid reviewId, CancellationToken ct = default)
        => SendAsync<ReviewDto>(HttpMethod.Patch, $"api/reviews/{reviewId}/approve", includeAuth: true, ct: ct);

    public Task<Result> DeleteReviewAsync(Guid reviewId, CancellationToken ct = default)
        => SendEmptyAsync(HttpMethod.Delete, $"api/reviews/{reviewId}", includeAuth: true, ct: ct);

    // CART
    public Task<Result<CartDto>> GetCartAsync(string? guestId = null, CancellationToken ct = default)
        => SendAsync<CartDto>(HttpMethod.Get, "api/cart", includeAuth: true, guestId: guestId, ct: ct);

    public Task<Result<CartDto>> AddToCartAsync(AddToCartRequest request, string? guestId = null, CancellationToken ct = default)
        => SendAsync<CartDto>(HttpMethod.Post, "api/cart/items", request, includeAuth: true, guestId: guestId, ct: ct);

    public Task<Result<CartDto>> UpdateCartItemAsync(Guid productId, UpdateCartItemRequest request, string? guestId = null, CancellationToken ct = default)
        => SendAsync<CartDto>(HttpMethod.Put, $"api/cart/items/{productId}", request, includeAuth: true, guestId: guestId, ct: ct);

    public Task<Result<CartDto>> RemoveCartItemAsync(Guid productId, string? guestId = null, CancellationToken ct = default)
        => SendAsync<CartDto>(HttpMethod.Delete, $"api/cart/items/{productId}", includeAuth: true, guestId: guestId, ct: ct);

    public Task<Result<CartDto>> MergeCartAsync(string guestId, string accessToken, CancellationToken ct = default)
        => SendWithExplicitTokenAsync<CartDto>(HttpMethod.Post, "api/cart/merge", new MergeCartRequest(guestId), accessToken, ct);

    // ADDRESSES
    public Task<Result<IReadOnlyList<AddressDto>>> GetMyAddressesAsync(CancellationToken ct = default)
        => SendAsync<IReadOnlyList<AddressDto>>(HttpMethod.Get, "api/addresses", includeAuth: true, ct: ct);

    public Task<Result<AddressDto>> CreateAddressAsync(CreateAddressRequest request, CancellationToken ct = default)
        => SendAsync<AddressDto>(HttpMethod.Post, "api/addresses", request, includeAuth: true, ct: ct);

    public Task<Result> DeleteAddressAsync(Guid id, CancellationToken ct = default)
        => SendEmptyAsync(HttpMethod.Delete, $"api/addresses/{id}", includeAuth: true, ct: ct);

    // COUPONS
    public Task<Result<CouponValidationResultDto>> ValidateCouponAsync(ValidateCouponRequest request, CancellationToken ct = default)
        => SendAsync<CouponValidationResultDto>(HttpMethod.Post, "api/coupons/validate", request, includeAuth: false, ct: ct);

    public Task<Result<IReadOnlyList<CouponDto>>> GetCouponsAsync(CancellationToken ct = default)
        => SendAsync<IReadOnlyList<CouponDto>>(HttpMethod.Get, "api/coupons", includeAuth: true, ct: ct);

    public Task<Result<CouponDto>> CreateCouponAsync(CreateCouponRequest request, CancellationToken ct = default)
        => SendAsync<CouponDto>(HttpMethod.Post, "api/coupons", request, includeAuth: true, ct: ct);

    public Task<Result<CouponDto>> ToggleCouponAsync(Guid id, CancellationToken ct = default)
        => SendAsync<CouponDto>(HttpMethod.Patch, $"api/coupons/{id}/toggle", includeAuth: true, ct: ct);

    // ORDERS & PAYMENTS
    public Task<Result<OrderDetailDto>> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default)
        => SendAsync<OrderDetailDto>(HttpMethod.Post, "api/orders", request, includeAuth: true, ct: ct);

    public Task<Result<PagedResult<OrderSummaryDto>>> GetMyOrdersAsync(int pageNumber = 1, CancellationToken ct = default)
        => SendAsync<PagedResult<OrderSummaryDto>>(HttpMethod.Get, $"api/orders/my?pageNumber={pageNumber}&pageSize=10", includeAuth: true, ct: ct);

    public Task<Result<OrderDetailDto>> GetOrderByIdAsync(Guid id, CancellationToken ct = default)
        => SendAsync<OrderDetailDto>(HttpMethod.Get, $"api/orders/{id}", includeAuth: true, ct: ct);

    public Task<Result<OrderDetailDto>> CancelOrderAsync(Guid id, CancelOrderRequest request, CancellationToken ct = default)
        => SendAsync<OrderDetailDto>(HttpMethod.Post, $"api/orders/{id}/cancel", request, includeAuth: true, ct: ct);

    public Task<Result<PagedResult<OrderSummaryDto>>> GetAdminOrdersAsync(OrderFilterQuery query, CancellationToken ct = default)
    {
        var qs = $"pageNumber={query.PageNumber}&pageSize={query.PageSize}"
            + (query.Status.HasValue ? $"&status={query.Status.Value}" : string.Empty)
            + (!string.IsNullOrWhiteSpace(query.Search) ? $"&search={Uri.EscapeDataString(query.Search)}" : string.Empty);
        return SendAsync<PagedResult<OrderSummaryDto>>(HttpMethod.Get, $"api/orders/admin?{qs}", includeAuth: true, ct: ct);
    }

    public Task<Result<OrderDetailDto>> MarkOrderPreparingAsync(Guid id, CancellationToken ct = default)
        => SendAsync<OrderDetailDto>(HttpMethod.Patch, $"api/orders/{id}/preparing", includeAuth: true, ct: ct);

    public Task<Result<OrderDetailDto>> ShipOrderAsync(Guid id, ShipOrderRequest request, CancellationToken ct = default)
        => SendAsync<OrderDetailDto>(HttpMethod.Patch, $"api/orders/{id}/ship", request, includeAuth: true, ct: ct);

    public Task<Result<OrderDetailDto>> DeliverOrderAsync(Guid id, CancellationToken ct = default)
        => SendAsync<OrderDetailDto>(HttpMethod.Patch, $"api/orders/{id}/deliver", includeAuth: true, ct: ct);

    public Task<Result<PaymentResultDto>> PayOrderAsync(ProcessPaymentRequest request, CancellationToken ct = default)
        => SendAsync<PaymentResultDto>(HttpMethod.Post, "api/payments/pay", request, includeAuth: true, ct: ct);

    // REPORTS
    public Task<Result<DashboardSummaryDto>> GetDashboardAsync(CancellationToken ct = default)
        => SendAsync<DashboardSummaryDto>(HttpMethod.Get, "api/reports/dashboard", includeAuth: true, ct: ct);

    public async Task<Result<byte[]>> DownloadSalesExcelAsync(CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/reports/sales/excel");
        await AttachBearerTokenAsync(request);

        using var response = await httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            return await ParseErrorResultAsync<byte[]>(response, ct);

        return Result.Success(await response.Content.ReadAsByteArrayAsync(ct));
    }

    public string GetAbsoluteImageUrl(string? relativeOrAbsoluteUrl)
    {
        if (string.IsNullOrWhiteSpace(relativeOrAbsoluteUrl))
            return "https://placehold.co/600x400/eef2f7/475569?text=ShopFlow";

        if (relativeOrAbsoluteUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            return relativeOrAbsoluteUrl;

        var publicBase = configuration["PublicApiBaseUrl"];
        var baseUrl = !string.IsNullOrWhiteSpace(publicBase)
            ? publicBase.TrimEnd('/')
            : httpClient.BaseAddress?.ToString().TrimEnd('/') ?? string.Empty;

        return $"{baseUrl}/{relativeOrAbsoluteUrl.TrimStart('/')}";
    }

    private async Task<Result<T>> SendAsync<T>(
        HttpMethod method,
        string url,
        object? body = null,
        bool includeAuth = false,
        string? guestId = null,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        if (includeAuth)
            await AttachBearerTokenAsync(request);

        if (!string.IsNullOrWhiteSpace(guestId))
            request.Headers.TryAddWithoutValidation("X-Guest-Id", guestId);

        try
        {
            using var response = await httpClient.SendAsync(request, ct);
            return await ParseResponseAsync<T>(response, ct);
        }
        catch (HttpRequestException)
        {
            return Result.Failure<T>(Error.Failure("API_UNREACHABLE", "API sunucusuna ulaşılamıyor. Lütfen ShopFlow.Api projesinin çalıştığından emin olun."));
        }
    }

    private async Task<Result<T>> SendWithExplicitTokenAsync<T>(
        HttpMethod method,
        string url,
        object body,
        string accessToken,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(method, url)
        {
            Content = JsonContent.Create(body, options: JsonOptions)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        try
        {
            using var response = await httpClient.SendAsync(request, ct);
            return await ParseResponseAsync<T>(response, ct);
        }
        catch (HttpRequestException)
        {
            return Result.Failure<T>(Error.Failure("API_UNREACHABLE", "API sunucusuna ulaşılamıyor."));
        }
    }

    private Task<Result> SendEmptyAsync(
        HttpMethod method,
        string url,
        bool includeAuth = false,
        CancellationToken ct = default)
        => SendEmptyAsync(method, url, null, includeAuth, ct);

    private async Task<Result> SendEmptyAsync(
        HttpMethod method,
        string url,
        object? body,
        bool includeAuth = false,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        if (includeAuth)
            await AttachBearerTokenAsync(request);

        try
        {
            using var response = await httpClient.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return Result.Success();

            var err = await ReadProblemDetailErrorAsync(response, ct);
            return Result.Failure(err);
        }
        catch (HttpRequestException)
        {
            return Result.Failure(Error.Failure("API_UNREACHABLE", "API sunucusuna ulaşılamıyor."));
        }
    }

    private async Task AttachBearerTokenAsync(HttpRequestMessage request)
    {
        var token = httpContextAccessor.HttpContext?.User.FindFirst("access_token")?.Value;

        if (string.IsNullOrWhiteSpace(token))
        {
            try
            {
                var state = await authStateProvider.GetAuthenticationStateAsync();
                token = state.User.FindFirst("access_token")?.Value;
            }
            catch (InvalidOperationException)
            {
                // Minimal API scope'unda AuthenticationStateProvider başlatılmamışsa yoksay
            }
        }

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    private static async Task<Result<T>> ParseResponseAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
            return await ParseErrorResultAsync<T>(response, ct);

        var data = await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
        return data is null
            ? Result.Failure<T>(Error.Failure("EMPTY_RESPONSE", "Sunucudan boş yanıt döndü."))
            : Result.Success(data);
    }

    private static async Task<Result<T>> ParseErrorResultAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        var error = await ReadProblemDetailErrorAsync(response, ct);
        return Result.Failure<T>(error);
    }

    private static async Task<Error> ReadProblemDetailErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var raw = await response.Content.ReadAsStringAsync(ct);
            if (!string.IsNullOrWhiteSpace(raw))
            {
                using var doc = JsonDocument.Parse(raw);
                var title = doc.RootElement.TryGetProperty("title", out var t) ? t.GetString() : null;
                var detail = doc.RootElement.TryGetProperty("detail", out var d) ? d.GetString() : null;

                var type = (int)response.StatusCode switch
                {
                    400 => ErrorType.Validation,
                    401 => ErrorType.Unauthorized,
                    403 => ErrorType.Forbidden,
                    404 => ErrorType.NotFound,
                    409 => ErrorType.Conflict,
                    _ => ErrorType.Failure
                };

                return new Error(title ?? response.StatusCode.ToString(), detail ?? "İşlem başarısız oldu.", type);
            }
        }
        catch
        {
            // Ignore JSON parse errors
        }

        return Error.Failure(response.StatusCode.ToString(), $"HTTP {(int)response.StatusCode} hatası oluştu.");
    }
}