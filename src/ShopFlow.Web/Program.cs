using System.Security;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.DTOs.Catalog;
using ShopFlow.Application.DTOs.Users;
using ShopFlow.Web.Components;
using ShopFlow.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddHttpContextAccessor();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "ShopFlow.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/giris";
        options.AccessDeniedPath = "/yetkisiz";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHealthChecks();

var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5100";

builder.Services.AddHttpClient<ShopFlowApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddScoped<CartStateService>();

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
else
{
    app.UseHttpsRedirection();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapHealthChecks("/health");

app.MapGet("/robots.txt", (HttpContext ctx) =>
{
    var baseUrl = $"{ctx.Request.Scheme}://{ctx.Request.Host}";
    var content = $"""
        User-agent: *
        Allow: /
        Disallow: /admin
        Disallow: /giris
        Disallow: /kayit
        Disallow: /sepet
        Disallow: /odeme
        Disallow: /adreslerim
        Disallow: /siparislerim
        Disallow: /profilim

        Sitemap: {baseUrl}/sitemap.xml
        """;

    return Results.Text(content, "text/plain; charset=utf-8");
});

app.MapGet("/sitemap.xml", async (HttpContext ctx, ShopFlowApiClient apiClient, CancellationToken ct) =>
{
    var baseUrl = $"{ctx.Request.Scheme}://{ctx.Request.Host}";
    var sb = new StringBuilder();
    sb.AppendLine("""<?xml version="1.0" encoding="UTF-8"?>""");
    sb.AppendLine("""<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">""");
    sb.AppendLine($"  <url><loc>{SecurityElement.Escape(baseUrl)}/</loc><changefreq>daily</changefreq><priority>1.0</priority></url>");
    sb.AppendLine($"  <url><loc>{SecurityElement.Escape(baseUrl)}/urunler</loc><changefreq>daily</changefreq><priority>0.9</priority></url>");

    var categoriesRes = await apiClient.GetCategoriesFlatAsync(ct);
    if (categoriesRes.IsSuccess)
    {
        foreach (var cat in categoriesRes.Value)
        {
            sb.AppendLine($"  <url><loc>{SecurityElement.Escape($"{baseUrl}/kategori/{cat.Slug}")}</loc><changefreq>weekly</changefreq><priority>0.8</priority></url>");
        }
    }

    var productsRes = await apiClient.GetProductsAsync(new ProductFilterQuery(PageNumber: 1, PageSize: 50), ct: ct);
    if (productsRes.IsSuccess)
    {
        foreach (var p in productsRes.Value.Items)
        {
            sb.AppendLine($"  <url><loc>{SecurityElement.Escape($"{baseUrl}/urun/{p.Slug}")}</loc><changefreq>daily</changefreq><priority>0.8</priority></url>");
        }
    }

    sb.AppendLine("</urlset>");
    return Results.Content(sb.ToString(), "application/xml; charset=utf-8");
});

app.MapPost("/account/update-profile", async (
    HttpContext httpContext,
    [FromForm] string userName,
    [FromForm] string? phoneNumber,
    ShopFlowApiClient apiClient,
    CancellationToken ct) =>
{
    if (httpContext.User.Identity?.IsAuthenticated != true)
        return Results.Redirect("/giris");

    var result = await apiClient.UpdateProfileAsync(new UpdateProfileRequest(userName, phoneNumber), ct);
    if (result.IsFailure)
        return Results.Redirect($"/profilim?error={Uri.EscapeDataString(result.Error.Message)}");

    var auth = result.Value;
    var displayName = !string.IsNullOrWhiteSpace(auth.User.UserName)
        ? auth.User.UserName
        : $"{auth.User.FirstName} {auth.User.LastName}";

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, auth.User.Id.ToString()),
        new(ClaimTypes.Name, displayName),
        new(ClaimTypes.Email, auth.User.Email),
        new("access_token", auth.AccessToken),
        new("refresh_token", auth.RefreshToken)
    };

    foreach (var role in auth.User.Roles)
        claims.Add(new Claim(ClaimTypes.Role, role));

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await httpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity),
        new AuthenticationProperties { IsPersistent = true, ExpiresUtc = auth.AccessTokenExpiresAt.AddDays(7) });

    return Results.Redirect("/profilim?status=profile-updated");
});

app.MapPost("/account/logout", async (HttpContext httpContext) =>
{
    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
});

app.MapPost("/account/logout-all", async (HttpContext httpContext, ShopFlowApiClient apiClient, CancellationToken ct) =>
{
    if (httpContext.User.Identity?.IsAuthenticated == true)
        await apiClient.LogoutApiAsync(ct);

    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/giris");
});

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();