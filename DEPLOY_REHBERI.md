# B2B_Telefon — Canlı Yayın (Supabase PostgreSQL + Render.com + Vercel) Rehberi

Bu rehber, projenin **Supabase (PostgreSQL)** veritabanı, **Render.com (Docker .NET 10 API)** sunucusu ve **Vercel (React + Vite)** ön yüzü ile canlıya alınması için hazırlanmıştır.

---

## 1. Supabase (PostgreSQL) Veritabanı Kurulumu

1. [Supabase Dashboard](https://supabase.com/dashboard) üzerinde **New Project** ile `b2b-telefon` adlı yeni ve temiz bir proje oluşturun (Bölge: **Central EU - Frankfurt** önerilir).
2. Güçlü bir veritabanı şifresi belirleyin (URI içinde sorun yaşamamak için yalnızca harf ve rakam içeren bir şifre önerilir).
3. Proje hazır olduğunda üst bardaki **Connect** butonuna tıklayın:
   - **ORMs / Connection String** sekmesini açın.
   - **Method** açılır listesinden mutlaka **`Session pooler`** (Port `5432`, IPv4 uyumlu) seçeneğini seçin. *(Not: `Direct connection` IPv6 kullandığı için yerel Windows ağlarında ve Render.com üzerinde bağlantı hatası verebilir.)*
4. Kopyaladığınız bağlantı dizesini yerel `c:\Projeler\B2B_Telefon\.env` dosyanıza `SUPABASE_DB_CONNECTION_STRING=...` olarak ekleyin (`[YOUR-PASSWORD]` kısmını gerçek şifrenizle değiştirin).
5. Backend ilk kez çalıştığında 16 tabloyu (`Roles`, `Users`, `Products`, `Orders`, `Shipments` vb.) `public` şeması altında otomatik oluşturur ve 24 örnek ürün ile 8 demo siparişi tohumlar. İsterseniz [supabase_postgres_schema.sql](file:///c:/Projeler/B2B_Telefon/database/supabase_postgres_schema.sql) dosyası da referans olarak hazırdır.

---

## 2. Backend Canlı Yayın — Render.com (.NET 10 Docker)

Projede çok aşamalı `Dockerfile` ve `render.yaml` hazırdır.

1. [Render Dashboard](https://dashboard.render.com) → **New +** → **Web Service** (veya **Blueprint** ile `render.yaml` dosyasını bağlayın).
2. GitHub deposu olarak **`KCanakli/b2b_telefon`** (`main` dalı) seçin.
   - **Runtime:** `Docker`
   - **Region:** `Frankfurt (EU Central)`
   - **Instance Type:** `Free`
3. **Environment Variables** bölümüne şu 6 ayarı girin:
   - `ASPNETCORE_ENVIRONMENT` = `Production`
   - `SUPABASE_DB_CONNECTION_STRING` = *(Supabase Session Pooler URI'niz)*
   - `JWT_SECRET_KEY` = *(En az 32 karakterlik gizli anahtar)*
   - `JWT_ISSUER` = `B2BTelefon.API`
   - `JWT_AUDIENCE` = `B2BTelefon.Web`
   - `CORS_ALLOWED_ORIGINS` = `https://b2b-telefon.vercel.app`
4. **Create Web Service** ile yayını başlatın.
5. Yayın tamamlandığında şu adresleri kontrol edin:
   - `https://<render-servis-adiniz>.onrender.com/api/health` (`"databaseProvider":"SupabasePostgreSQL"`)
   - `https://<render-servis-adiniz>.onrender.com/api/health/ready` (`"database":"connected"`)

> **Not (Ürün Görselleri):** Yüklenen ürün görselleri şu an `wwwroot/uploads/products` dizinine yazılır. Ücretsiz Render örneği uyuyup yeniden başlatıldığında yerel disk sıfırlanabileceği için kalıcı üretimde görsellerin Supabase Storage veya S3 uyumlu bir depolamaya taşınması önerilir.

---

## 3. Frontend Canlı Yayın — Vercel (React + Vite)

1. Render.com servis URL'nizi aldıktan sonra `frontend/vercel.json` dosyasındaki `/api/:path*` ve `/uploads/:path*` rewrite hedeflerini yeni Render URL'nizle güncelleyin ve GitHub'a push edin.
2. Vercel otomatik olarak `frontend` dizinini (`npm run build` → `dist`) yeniden yayınlar (`https://b2b-telefon.vercel.app`).
3. Aynı domain proxy mimarisi sayesinde `HttpOnly; SameSite=Strict` refresh token çerezleri tüm tarayıcılarda sorunsuz çalışır.
4. Son olarak `https://b2b-telefon.vercel.app/api/health/ready` adresinin `200 OK` ve `"database":"connected"` döndüğünü doğrulayın.
