# B2B_Telefon — Canlı Yayın (GitHub + Azure App Service + Vercel) Rehberi

Bu rehber, projenin güvenli biçimde GitHub'a yüklenmesi, .NET 10 Backend'in **Azure App Service** üzerine ve React Frontend'in **Vercel** üzerine canlıya alınması için hazırlanmıştır.

---

## 1. GitHub'a Yükleme

Projede yerel Git deposu ve ilk commit hazırdır (`.env` ve derleme klasörleri `.gitignore` ile otomatik hariç tutulmuştur).

1. GitHub üzerinde **yeni ve boş** bir depo oluşturun (README, `.gitignore` veya lisans eklemeyin).
2. Ardından şu iki komutu çalıştırın (veya depo URL'sini asistanla paylaşın):
   ```powershell
   cd c:\Projeler\B2B_Telefon
   git remote add origin https://github.com/KULLANICI_ADINIZ/B2B_Telefon.git
   git push -u origin main
   ```

---

## 2. Backend Canlı Yayın — Azure App Service (.NET 10)

1. Azure Portal → **Create a resource** → **Web App**:
   - **Runtime stack:** `.NET 10 (LTS)`
   - **Operating System:** Linux veya Windows
   - **Publish:** Code (veya GitHub Actions)
2. Oluşan Web App'in sol menüsünden **Settings → Environment variables** bölümüne şu 5 ayarı ekleyin (`.env` dosyanızdaki değerleri kullanın):
   - `AZURE_SQL_CONNECTION_STRING` = `Server=tcp:...;Initial Catalog=B2BTelefonDb;...`
   - `JWT_SECRET_KEY` = *(En az 32 karakterlik güçlü rastgele anahtar)*
   - `JWT_ISSUER` = `B2BTelefon.API`
   - `JWT_AUDIENCE` = `B2BTelefon.Web`
   - `CORS_ALLOWED_ORIGINS` = `https://UYGULAMANIZ.vercel.app` *(Vercel URL'niz oluştuktan sonra güncelleyin)*
3. **Azure SQL Güvenlik Duvarı:**
   - Azure SQL Server → **Güvenlik → Ağ İletişimi** ekranında **"Azure hizmetlerinin ve kaynaklarının bu sunucuya erişmesine izin ver"** seçeneğinin işaretli olduğundan emin olun.
4. Backend'i App Service'e deploy edin (Deployment Center → GitHub seçebilir veya Visual Studio / Azure CLI ile yayınlayabilirsiniz; çalışma klasörü `backend/B2B.API` olmalıdır).
5. Yayından sonra şu adreslerden API ve Azure SQL bağlantısını doğrulayın:
   - `https://B2B-TELEFON-API.azurewebsites.net/api/health`
   - `https://B2B-TELEFON-API.azurewebsites.net/api/health/ready` (`"database":"connected"` dönmelidir)

> **Not (Ürün Görselleri):** Yüklenen görseller şu an `wwwroot/uploads/products` dizinine yazılır. App Service üzerinde yeniden dağıtım/ölçekleme sırasında görsellerin korunması için App Service disk kalıcılığı (`WEBSITES_ENABLE_APP_SERVICE_STORAGE=true`) etkinleştirilebilir veya ileride Azure Blob Storage'a geçilebilir.

---

## 3. Frontend Canlı Yayın — Vercel (React + Vite)

1. `frontend/vercel.json` dosyasındaki `https://B2B-TELEFON-API.azurewebsites.net` adresini, 2. adımda oluşan **gerçek Azure App Service URL'niz** ile değiştirin ve değişikliği GitHub'a push edin.
2. Vercel → **Add New... → Project** ekranından GitHub deponuzu seçin:
   - **Framework Preset:** `Vite`
   - **Root Directory:** `frontend` *(Çok önemli)*
   - **Build Command:** `npm run build`
   - **Output Directory:** `dist`
3. **Deploy** butonuna basın.
4. `frontend/vercel.json` içindeki `/api/:path*` ve `/uploads/:path*` rewrite kuralları sayesinde tüm API çağrıları aynı domain üzerinden proxy'lenir; `HttpOnly; SameSite=Strict` refresh token çerezi tüm masaüstü ve mobil tarayıcılarda sorunsuz çalışır.
5. Vercel'in verdiği `https://....vercel.app` adresini Azure App Service üzerindeki `CORS_ALLOWED_ORIGINS` ayarına eklemeyi unutmayın.
