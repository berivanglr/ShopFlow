# ShopFlow – Kurumsal E-Ticaret ve Sipariş Yönetim Platformu

ShopFlow; **Clean Architecture**, **Rich Domain Model (OOP)**, **SOLID** prensipleri ve **Production-Ready** güvenlik/performans standartlarıyla geliştirilmiş; **.NET 10**, **ASP.NET Core Web API** ve **Blazor Web App** tabanlı, masaüstü ve mobil uyumlu tam kapsamlı bir e-ticaret platformudur.

---

## 🌐 Canlı Demo (Live Demo)

* **Web Mağaza & Yönetim Paneli:** https://shopflow-3bsj.onrender.com
* **API Sağlık Kontrolü:** https://shopflow-api-p1r9.onrender.com/health
* **Google SEO Sitemap:** https://shopflow-3bsj.onrender.com/sitemap.xml

> **Demo Kullanım Notu:** Uygulama ücretsiz bulut planında (**Render Free Tier + Neon PostgreSQL**) çalıştığı için 15 dakika işlem yapılmadığında uyku moduna geçer; ilk açılışta ~30–45 saniye sürebilir.
> * `/kayit` sayfasından kendi müşteri hesabınızı oluşturup sepet, favori, adres, kupon, sipariş ve yorum akışlarını test edebilirsiniz.
> * Ödeme adımında test simülasyonu aktiftir (`FakePaymentGateway`): Başarılı ödeme için `4543600012345678` (Ay: `12`, Yıl: `2029`, CVC: `123`), banka reddi simülasyonu için sonu `0000` ile biten 16 haneli bir kart numarası kullanabilirsiniz.

---

## Kullanılan Teknolojiler ve Mimari

| Katman | Teknoloji |
| :--- | :--- |
| **Backend API** | C# 14 / .NET 10, ASP.NET Core Web API, Scalar OpenAPI |
| **Frontend** | Blazor Web App (Google SEO için Static SSR + InteractiveServer Islands), Bootstrap 5, Responsive UI |
| **Veritabanı & ORM** | SQL Server & PostgreSQL (Neon), Entity Framework Core 10 (Fluent API, Interceptors, Dual-Provider) |
| **Kimlik & Güvenlik** | ASP.NET Core Identity, JWT + Refresh Token Rotation, BFF `HttpOnly` Cookie Auth, Rate Limiting, CORS, IDOR Koruması |
| **Doğrulama & Hata** | FluentValidation, Result Pattern (`Result<T>`), RFC 7807 `GlobalExceptionHandler` |
| **Önbellek & Rapor** | Redis (`IDistributedCache` + Fail-Safe In-Memory Fallback), ClosedXML (Excel `.xlsx`) |
| **Loglama & Test** | Serilog (Console + Rolling File), xUnit (Unit & Integration Tests) |
| **Dağıtım & SEO** | Docker, Docker Compose, Render, Neon.tech, Dinamik `sitemap.xml` & `robots.txt` |

---

## Öne Çıkan Özellikler

### Müşteri Deneyimi & Vitrin
* **Responsive Modern Tasarım:** Masaüstü ve mobil ekranlara tam uyumlu arayüz, cam efektli (*glassmorphism*) yapışkan üst menü ve otomatik `% İndirim` hesaplayan ürün kartları.
* **Hızlı İnceleme (Quick View) Modalı:** Kullanıcılar sayfadan ayrılmadan ürün kartına tıklayıp çoklu görsel galerisini gezebilir, açıklamayı inceleyip sepete ekleyebilir.
* **Akıllı Sepet Deneyimi & Sepet Birleştirme:** Kart üzerinde tek tıkla `[ - ] Adet [ + ]` seçicisi açılır; ziyaretçiler üye olmadan (`X-Guest-Id`) sepete ürün ekleyebilir ve giriş yaptığında misafir sepeti otomatik olarak üye sepetiyle birleşir.
* **Ücretsiz Kargo Barı & Sipariş Takibi:** Sepette dinamik ücretsiz kargo ilerleme çubuğu (`1500 ₺`), adım adım ödeme akışı ve sipariş detayında 4 aşamalı zaman çizelgesi (*Ödeme → Hazırlanıyor → Kargoda → Teslim*).
* **Favoriler & Hesap Yönetimi (`/profilim`):** Ürün kartlarından tek tıkla favorilere ekleme/çıkarma, sipariş özeti kartları, sabit kimlik bilgileri yanında değiştirilebilir benzersiz kullanıcı adı (`UserName`), şifre güncelleme, kullanıcının kendi yorumlarını yönetmesi ve tüm oturumlardan güvenli çıkış.

### Yönetim Paneli (`/admin` — `Admin` & `Manager` Rolleri)
* **Dashboard & Excel Raporlama:** Toplam/aylık ciro, en çok satılan ürünler, kritik stok uyarıları ve ClosedXML ile biçimli `.xlsx` satış raporu indirme.
* **Katalog & Stok Yönetimi:** Sınırsız alt kategori desteği, Türkçe karakter uyumlu SEO `Slug` üretimi, dosya veya kalıcı harici URL (`https://...`) ile çoklu ürün görseli ekleme/ana görsel seçme, denetlenebilir `StockMovement` geçmişi.
* **Sipariş, Kupon & Yorum Moderasyonu:** Sipariş durum geçişleri ve kargo takip girişi, yüzdelik/sabit tutarlı kupon yönetimi, müşteri yorum onay mekanizması.

---

## Öne Çıkan Mühendislik Kararları

* **Clean Architecture & Rich Domain Model (OOP/SOLID):** `Domain` katmanı 0 dış bağımlılıkla saf kalır. Entity'ler `private set`, `IReadOnlyCollection` ve guard metotlarıyla korunur; `Order` durum makinesi ve `ShippingAddress` Value Object ile domain değişmezleri garanti altına alınır.
* **Eşzamanlılık ve Transaction Güvenliği:** `Inventories` tablosunda SQL Server `RowVersion` / PostgreSQL `xmin` (Optimistic Concurrency) ve `EnableRetryOnFailure` uyumlu `UnitOfWork.ExecuteInTransactionAsync` kullanılır. Aynı anda iki kullanıcının son ürünü alması engellenir.
* **Snapshot Deseni:** Sipariş oluşturulduğu anda ürün adı, SKU, birim fiyat ve teslimat adresi kopyalanır; sonraki ürün fiyatı veya adres değişiklikleri geçmiş siparişleri etkilemez.
* **Merkezi Audit & Soft Delete:** `AuditableEntityInterceptor` ile tüm `CreatedAt`, `UpdatedAt`, `IsDeleted` alanları ve `IsDeleted = 0` Global Query Filter / Filtered Unique Index kuralları otomatik yönetilir.
* **Strategy Pattern (`IPaymentGateway`) & Çift Veritabanı:** Ödeme sağlayıcısı (`FakePaymentGateway` / `Iyzico` hazır yapısı) ve dosya depolama (`IFileStorageService`) soyutlanmıştır. `Infrastructure` katmanı yapılandırmaya göre yerelde SQL Server, bulutta PostgreSQL (Neon) kullanır.

---

## Klasör Yapısı

```text
ShopFlow/
├── ShopFlow.slnx
├── Dockerfile.api
├── Dockerfile.web
├── docker-compose.yml
├── src/
│   ├── ShopFlow.Domain/           # Entity'ler, Value Object'ler, Enum'lar, DomainException
│   ├── ShopFlow.Application/      # Servisler, DTO'lar, FluentValidation, Soyutlamalar
│   ├── ShopFlow.Infrastructure/   # EF Core (SQL Server & PostgreSQL), Identity, JWT, Redis, ClosedXML
│   ├── ShopFlow.Api/              # RESTful Controllers, Rate Limiting, GlobalExceptionHandler, Serilog
│   └── ShopFlow.Web/              # Blazor Web App (Static SSR + InteractiveServer), BFF Cookie Auth
└── tests/
    ├── ShopFlow.UnitTests/        # Domain & Application birim testleri (xUnit)
    └── ShopFlow.IntegrationTests/ # WebApplicationFactory API entegrasyon testleri