# B2B_Telefon Projesi Kuralları ve Kalıcı Hafıza

Bu dosya, yalnızca `c:\Projeler\B2B_Telefon` projesine özel mimari, veri, güvenlik ve çalışma kurallarını yeni oturumlarda eksiksiz hatırlamak için oluşturulmuştur.

## 1. Tam İzolasyon Kuralı (Zorunlu)
- **Klasör Sınırı:** Bu projenin tüm kodları, verileri, ayarları, bağımlılıkları ve kalıcı kuralları **tamamen `c:\Projeler\B2B_Telefon`** klasörüne özeldir.
- Diğer çalışma alanlarının (`SpsWebBI`, `Lilu`, `SebnemCalisma` vb.) kuralları, verileri veya ayarları bu projeye asla karıştırılmaz; buradaki kararlar da diğer projeleri etkilemez.

## 2. Çalışma Prensibi (Zorunlu)
- **Tek Turda Doğrudan Uygulama:** İstek netse onay beklemeden doğrudan uygulanır ve kısaca Türkçe raporlanır; yalnızca belirsiz veya kritik/mimari kararlarda önce kullanıcıya sorulur.
- **İngilizce Prompt → Türkçe Yanıt:** Kullanıcı İngilizce yazsa dahi tüm açıklamalar, sorular, kod içi kullanıcı metinleri ve raporlamalar **Türkçe** yapılır (gereksiz karşılaştırma açıklamaları yazılmaz).
- **Gizli Anahtar & `.env` Kuralı:** `SUPABASE_DB_CONNECTION_STRING`, `AZURE_SQL_CONNECTION_STRING`, `JWT_SECRET_KEY` gibi gizli anahtarlar yalnızca `.gitignore` içindeki `c:\Projeler\B2B_Telefon\.env` dosyasında tutulur ve **yapay zeka tarafından asla okunmaz**.
- **PowerShell Komutları:** Windows PowerShell 5.1 kısıtları nedeniyle `dotnet` komutlarından önce `$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'; $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1';` eklenir; Node tarafında `npm.cmd` / `npx.cmd` kullanılır.
- **Git / GitHub:** Commit/push yalnızca kullanıcı istediğinde yapılır; push öncesi bu dosya güncel tutulur.

## 3. Onaylanmış Teknoloji, Veritabanı ve Mimari Kararlar
- **Backend (`c:\Projeler\B2B_Telefon\backend\B2B.slnx`):** ASP.NET Core **10.0** Web API (Clean / Katmanlı Mimari: `B2B.Domain`, `B2B.Application`, `B2B.Infrastructure`, `B2B.API`, `B2B.Tests`).
- **Veritabanı:** Birincil olarak **Supabase (PostgreSQL)** — EF Core 10 (`Npgsql.EntityFrameworkCore.PostgreSQL` 10.0, `EnableRetryOnFailure`), `DatabaseConfigurationHelper` ile Supabase Session Pooler (IPv4, Port `5432`) URI normalizasyonu, Docker/Linux WebP görsel işleme için `SkiaSharp.NativeAssets.Linux.NoDependencies`, açılışta `public.Roles` tablosu yoksa 16 tabloyu otomatik oluşturma, idempotent referans şema (`database/supabase_postgres_schema.sql`) ve `62/62` test (`AZURE_SQL_CONNECTION_STRING` / Azure SQL yedek uyumluluğu da korunur).
  - **Önemli MS SQL Kuralı:** Çoklu kademeli silme (multiple cascade path) hatasını önlemek için çapraz FK'lerde `DeleteBehavior.Restrict`, yalnızca sahip olunan alt koleksiyonlarda `DeleteBehavior.Cascade` kullanılır.
  - **Sipariş Bütünlüğü:** `OrderItems` tablosu sipariş anındaki `ProductCodeSnapshot`, `ProductNameSnapshot`, `UnitPriceSnapshot`, `Quantity` ve `LineTotal` değerlerini dondurarak saklar; tutarlar her zaman sunucu tarafında hesaplanır.
- **Frontend (`c:\Projeler\B2B_Telefon\frontend`):** React 19 + TypeScript + Vite + Tailwind CSS v4.
- **5 Farklı Tema:** `corporate-navy` (Kurumsal Lacivert), `modern-minimal` (Modern Minimal), `dark-executive` (Koyu Yönetici), `warm-commerce` (Sıcak Ticaret), `tech-cyan` (Teknoloji & Mobil).
- **Siber Güvenlik:** PBKDF2-HMAC-SHA512 parola özetleme, JWT (15 dk) + `HttpOnly` Refresh Token Rotation, Rate Limiting / Brute-Force koruması, `[Authorize(Roles = ...)]`, IDOR önlemi (`DealerId` yalnızca JWT claim'den okunur), Security Headers Middleware, Magic-Byte + SkiaSharp görsel doğrulama.

## 4. Geliştirme Aşamaları Takibi
1. Proje mimarisi ve teknoloji seçimi — **TAMAMLANDI** (`B2B.slnx`, `frontend/`)
2. Veritabanı tasarımı (Azure MS SQL + EF Core Migration + Seed + Test) — **TAMAMLANDI** (`InitialCreate`, `database/azure_sql_schema.sql`, `4/4` test geçti)
3. Kullanıcı girişi ve yetkilendirme — **TAMAMLANDI** (JWT Access + HttpOnly Refresh Token Rotation, 5 hatalı giriş kilidi, RBAC, Frontend Login/AuthContext, `10/10` test + canlı Azure SQL uçtan uca doğrulama)
4. Admin paneli ve dashboard — **TAMAMLANDI** (8 KPI kartı, SVG Donut & 14 günlük Satış Trendi grafiği, Son Siparişler tablosu, Bayi Yönetimi CRUD + pasife alma token iptali, `15/15` test + canlı Azure SQL doğrulaması)
5. Ürün ve telefon markası yönetimi — **TAMAMLANDI** (`SkiaSharp` WebP görsel optimizasyonu, çoklu telefon markası eşleştirme, kategori/marka/ürün CRUD, `23/23` test + canlı Azure SQL doğrulaması)
6. Ürün listeleme ve filtreleme — **TAMAMLANDI** (Çoklu marka/kategori/fiyat aralığı/Türkçe çoklu kelime arama, kart/tablo görünümü, `20/50/100` sayfalama, ürün detay modalı, `29/29` test + canlı Azure SQL doğrulaması)
7. Bayi paneli — **TAMAMLANDI** (Yatay Bayi Layout, 5 KPI kartı, son siparişler & kargo takip linki, sıkı JWT `dealer_id` izolasyonu, `32/32` test + canlı Azure SQL doğrulaması)
8. Sepet yönetimi — **TAMAMLANDI** (Kalıcı sunucu sepeti, sunucu taraflı satır/genel toplam hesaplama, canlı menü rozeti, `37/37` test + canlı Azure SQL doğrulaması)
9. Sipariş yönetimi — **TAMAMLANDI** (Sepetten atomik sipariş oluşturma, `ORD-...` otomatik no, dondurulmuş `OrderItem` snapshot, `OrderStatusHistory`, 7 aşamalı Admin yönetimi, 6 gruplu Bayi sipariş takip ekranı & IDOR koruması, `43/43` test + canlı Azure SQL doğrulaması)
10. Kargo takip sistemi — **TAMAMLANDI** (Admin kargo tanımlama/güncelleme/silme, kargo firmaları CRUD & `https://` URL güvenlik doğrulaması, `ICargoTrackingProviderResolver` genişletilebilir API mimarisi, bayi kargo takip yönlendirmesi, `48/48` test + canlı Azure SQL doğrulaması)
11. Beş farklı tema — **TAMAMLANDI** (Renk, menü/sidebar, buton yarıçapı, kart gölgesi ve tablo yoğunluğuyla ayrışan 5 tema CSS token sistemi + görsel paletli `ThemeSwitcher` + Azure SQL senkronizasyonu)
12. Responsive tasarım iyileştirmeleri — **TAMAMLANDI** (`viewport-fit=cover`, Portrait/Landscape uyumu, Bayi sabit mobil alt bar, mobilde açılır-kapanır katalog filtreleri, Sepet & Siparişler mobil kart görünümleri)
13. Test ve performans optimizasyonu — **TAMAMLANDI** (Brotli/Gzip Response Compression, Global IP Rate Limiter, `/uploads/products` immutable `Cache-Control`, `/api/health/ready` DB hazırlık endpoint'i, EF Core `.AsSplitQuery()` sorgu optimizasyonu, `React.lazy` + Vite vendor chunk bölünmesi ile `469.82 kB → 22.87 kB` ana bundle küçülmesi, görsel `loading="lazy"`, 4 eski shell/placeholder dosya temizliği, Release build `0 Uyarı / 0 Hata`, `51/51` test geçti)

## 5. Yerel Çalıştırma Komutları
- **Terminal 1 (Backend API):**
  `dotnet run --project c:\Projeler\B2B_Telefon\backend\B2B.API`
- **Terminal 2 (Frontend Web):**
  `cd c:\Projeler\B2B_Telefon\frontend; npm.cmd run dev`
- **Tarayıcı:** `http://localhost:5173`
- **Demo Hesaplar:** Admin `admin@b2btelefon.com` / `Admin123!` | Bayi 1 `bayi1@b2btelefon.com` / `Bayi123!` | Bayi 2 `bayi2@b2btelefon.com` / `Bayi123!`

## 6. Canlı Yayın ve CI/CD Yapısı (GitHub + Supabase + Render.com + Vercel)
- **GitHub Deposu:** `https://github.com/KCanakli/b2b_telefon` (`main` dalı, `.env` kesinlikle `.gitignore` ile hariç tutulur).
- **Veritabanı (Supabase PostgreSQL):** `b2b-telefon` projesi (Frankfurt); Session Pooler (IPv4, Port `5432`) URI'si `SUPABASE_DB_CONNECTION_STRING` ile bağlanır. İlk çalışmada `public` şemasında 16 tabloyu oluşturup 24 ürün + 8 demo sipariş tohumlar.
- **Backend (Render.com — Docker `.NET 10`, Frankfurt):** Uygulama adı `b2b-telefon-api`, canlı adres `https://b2b-telefon-api.onrender.com`; kök dizindeki `Dockerfile`, `.dockerignore` ve `render.yaml` ile ücretsiz Docker Web Service olarak dağıtılır (`Program.cs` içinde `UseForwardedHeaders()` etkin).
- **Frontend (Vercel):** Proje `b2b-telefon` (`team_VgH12zBksbZy4KcGrENOEvMC`), kök dizin `frontend`, canlı adres `https://b2b-telefon.vercel.app`. `frontend/vercel.json` rewrite kurallarıyla `/api/*` ve `/uploads/*` istekleri aynı-origin olarak Backend'e yönlendirilir (`HttpOnly; SameSite=Strict` çerez uyumu + direkt hat sorununa karşı koruma).
- **Otomatik Dağıtım (CI/CD):** `main` dalına her push'ta Render.com Backend Docker imajını ve Vercel Frontend'i otomatik yayınlar. Eski Azure workflow'u (`.github/workflows/main_b2b-telefon-api.yml`) ise yalnızca manuel `workflow_dispatch` ile tetiklenecek şekilde sınırlandırılmıştır.
- **Render.com Ortam Değişkenleri:** `ASPNETCORE_ENVIRONMENT=Production`, `SUPABASE_DB_CONNECTION_STRING`, `JWT_SECRET_KEY`, `JWT_ISSUER=B2BTelefon.API`, `JWT_AUDIENCE=B2BTelefon.Web`, `CORS_ALLOWED_ORIGINS=https://b2b-telefon.vercel.app`.
- **Canlı Sağlık Kontrol Adresleri:** `https://b2b-telefon.vercel.app/api/health` (`databaseProvider: "SupabasePostgreSQL"`) ve `https://b2b-telefon.vercel.app/api/health/ready` (`database: "connected"`).
- **Yayın Rehberi:** `DEPLOY_REHBERI.md`.
