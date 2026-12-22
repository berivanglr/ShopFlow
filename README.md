# ShopFlow – Kurumsal E-Ticaret ve Sipariş Yönetim Platformu


## 🌐 Canlı Demo (Live Demo)

* **Web Mağaza:** https://shopflow-3bsj.onrender.com
* **API Health Check:** https://shopflow-api-p1r9.onrender.com/health
* **SEO Sitemap:** https://shopflow-3bsj.onrender.com/sitemap.xml

> **Not:** Ücretsiz sunucu (Render Free Tier) üzerinde barındırıldığı için 15 dakika işlem yapılmadığında uyku moduna geçer; ilk açılışta ~30–45 saniye sürebilir.
> **Test Ödeme Kartı:** `/kayit` üzerinden yeni müşteri hesabı oluşturup sepete ürün ekleyebilir, ödeme adımında test için `4543600012345678` (Ay: `12`, Yıl: `2029`, CVC: `123`) kart bilgilerini kullanabilirsiniz.

ShopFlow; **Clean Architecture**, **OOP (Rich Domain Model)**, **SOLID** prensipleri ve **Production-Ready** güvenlik/performans standartlarıyla geliştirilmiş, **.NET 10**, **ASP.NET Core Web API** ve **Blazor Web App** tabanlı tam kapsamlı bir e-ticaret sistemidir.

## Kullanılan Teknolojiler ve Mimari

| Katman | Teknoloji |
| :--- | :--- |
| **Backend API** | C# 14 / ASP.NET Core 10 Web API, Scalar OpenAPI |
| **Frontend** | Blazor Web App (Google SEO için Static SSR + InteractiveServer) |
| **Veritabanı & ORM** | SQL Server, Entity Framework Core 10 (Fluent API & Interceptors) |
| **Kimlik & Güvenlik** | ASP.NET Core Identity, JWT + Refresh Token Rotation, BFF Cookie Auth, Rate Limiting |
| **Doğrulama & Hata** | FluentValidation, Result Pattern, RFC 7807 GlobalExceptionHandler |
| **Önbellek & Rapor** | Redis (`IDistributedCache` + Fail-Safe Fallback), ClosedXML (Excel `.xlsx`) |
| **Loglama & Test** | Serilog (Console + Rolling File), xUnit (Unit & Integration Tests) |
| **Dağıtım** | Docker & Docker Compose |

## Öne Çıkan Mühendislik Kararları

* **Rich Domain Model & State Machine:** Entity sınıfları `private set` ve kapsüllenmiş metotlarla korunur (`Inventory.DecreaseStockForSale`, `Order.Cancel`). Kargoya verilmiş siparişin iptal edilmesi veya stoğun eksiye düşmesi domain katmanında engellenir.
* **Eşzamanlılık ve Transaction Güvenliği:** `Inventories` tablosunda SQL Server **`RowVersion` (Optimistic Concurrency)** ve `SqlServerRetryingExecutionStrategy` uyumlu atomik transaction kullanılır. Aynı anda iki kullanıcının son ürünü alması engellenir.
* **Snapshot Deseni:** Sipariş oluşturulduğu anda ürün adı, SKU, birim fiyat ve teslimat adresi (`ShippingAddress` Value Object) kopyalanır; sonraki fiyat veya adres değişiklikleri geçmiş siparişleri etkilemez.
* **Merkezi Audit & Soft Delete:** `AuditableEntityInterceptor` ile tüm `CreatedAt`, `UpdatedAt` ve `IsDeleted` işlemleri ve EF Core Global Query Filter otomatik yönetilir.
* **Strategy Pattern (`IPaymentGateway`):** Ödeme sağlayıcısı soyutlanmıştır (`FakePaymentGateway`); mevcut kodu değiştirmeden İyzico/Stripe entegre edilebilir.
* **Google SEO:** Static SSR ürün/kategori sayfaları, Türkçe karakter destekli SEO `Slug`, dinamik `<meta>` etiketleri, `/robots.txt` ve `/sitemap.xml`.

## Çalıştırma

### Yerel Geliştirme
1. `src/ShopFlow.Api/appsettings.Development.json` içindeki LocalDB bağlantı dizesini doğrulayın.
2. İki ayrı terminalde başlatın:
   ```bash
   dotnet run --project src/ShopFlow.Api
   dotnet run --project src/ShopFlow.Web


