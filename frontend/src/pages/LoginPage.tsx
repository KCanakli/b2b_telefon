import { useState, type FormEvent } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import { AlertCircle, Eye, EyeOff, Lock, Mail, ShieldCheck, Smartphone } from 'lucide-react';
import { ThemeSwitcher } from '../components/ThemeSwitcher';
import { useAuth } from '../contexts/AuthContext';
import { ApiError } from '../services/apiClient';

export function LoginPage() {
  const { user, isLoading, login } = useAuth();
  const navigate = useNavigate();

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  if (!isLoading && user) {
    return <Navigate to={user.role === 'Admin' ? '/admin' : '/dealer'} replace />;
  }

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setErrorMessage(null);
    setSubmitting(true);

    try {
      const loggedInUser = await login(email.trim(), password);
      navigate(loggedInUser.role === 'Admin' ? '/admin' : '/dealer', { replace: true });
    } catch (err) {
      if (err instanceof ApiError) {
        setErrorMessage(err.message);
      } else {
        setErrorMessage('Giriş yapılırken beklenmeyen bir hata oluştu.');
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="flex min-h-screen flex-col justify-between px-4 py-6 sm:px-6 lg:px-8">
      <div className="mx-auto flex w-full max-w-5xl items-center justify-between">
        <div className="flex items-center gap-2.5">
          <div
            className="flex h-10 w-10 items-center justify-center shadow-xs"
            style={{
              backgroundColor: 'var(--accent-primary)',
              color: 'var(--accent-text)',
              borderRadius: 'var(--radius-btn)'
            }}
          >
            <Smartphone className="h-5 w-5" />
          </div>
          <div>
            <p className="text-sm font-bold leading-tight">B2B Telefon</p>
            <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
              Toptan Yedek Parça &amp; Bayi Portalı
            </p>
          </div>
        </div>
        <ThemeSwitcher />
      </div>

      <main className="mx-auto my-8 grid w-full max-w-5xl grid-cols-1 gap-6 lg:grid-cols-12 lg:items-stretch">
        <section
          className="hidden flex-col justify-between border p-8 lg:col-span-5 lg:flex"
          style={{
            backgroundColor: 'var(--bg-surface)',
            borderColor: 'var(--border-color)',
            borderRadius: 'var(--radius-card)',
            boxShadow: 'var(--card-shadow)'
          }}
        >
          <div className="space-y-4">
            <span
              className="inline-flex items-center gap-1.5 px-3 py-1 text-xs font-semibold"
              style={{
                backgroundColor: 'var(--accent-soft)',
                color: 'var(--accent-primary)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              <ShieldCheck className="h-3.5 w-3.5" />
              Kurumsal B2B Güvenlik Altyapısı
            </span>

            <h1 className="text-2xl font-bold tracking-tight">
              Bayi Sipariş ve Ürün Yönetim Sistemine Hoş Geldiniz
            </h1>
            <p className="text-sm leading-relaxed" style={{ color: 'var(--text-secondary)' }}>
              Marka bazlı hızlı parça arama, anlık sepet tutarı hesaplama, sipariş durum takibi ve
              kargo entegrasyonu tek portalda yönetilir.
            </p>
          </div>

          <ul className="space-y-2.5 pt-6 text-xs" style={{ color: 'var(--text-secondary)' }}>
            <li className="flex items-center gap-2">
              <span
                className="h-2 w-2 rounded-full"
                style={{ backgroundColor: 'var(--accent-primary)' }}
              />
              Rol bazlı Admin &amp; Bayi erişim ayrımı
            </li>
            <li className="flex items-center gap-2">
              <span
                className="h-2 w-2 rounded-full"
                style={{ backgroundColor: 'var(--accent-primary)' }}
              />
              HttpOnly yenileme çerezi ve brute-force koruması
            </li>
            <li className="flex items-center gap-2">
              <span
                className="h-2 w-2 rounded-full"
                style={{ backgroundColor: 'var(--accent-primary)' }}
              />
              Kullanıcı hesabına kaydedilen 5 farklı arayüz teması
            </li>
          </ul>
        </section>

        <section
          className="border p-6 sm:p-8 lg:col-span-7"
          style={{
            backgroundColor: 'var(--bg-surface)',
            borderColor: 'var(--border-color)',
            borderRadius: 'var(--radius-card)',
            boxShadow: 'var(--card-shadow)'
          }}
        >
          <div className="mb-6">
            <h2 className="text-xl font-bold tracking-tight sm:text-2xl">Sisteme Giriş</h2>
            <p className="mt-1 text-sm" style={{ color: 'var(--text-secondary)' }}>
              Devam etmek için yönetici veya bayi e-posta adresinizle oturum açın.
            </p>
          </div>

          {errorMessage && (
            <div
              role="alert"
              className="mb-5 flex items-start gap-2.5 border border-red-300 bg-red-50 px-4 py-3 text-sm text-red-800 dark:border-red-800 dark:bg-red-950/50 dark:text-red-200"
              style={{ borderRadius: 'var(--radius-btn)' }}
            >
              <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" />
              <span>{errorMessage}</span>
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-4">
            <div>
              <label htmlFor="email" className="mb-1.5 block text-sm font-medium">
                E-posta Adresi
              </label>
              <div className="relative">
                <Mail
                  className="pointer-events-none absolute top-1/2 left-3 h-4 w-4 -translate-y-1/2"
                  style={{ color: 'var(--text-secondary)' }}
                />
                <input
                  id="email"
                  name="email"
                  type="email"
                  autoComplete="email"
                  required
                  maxLength={180}
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder="ornek@b2btelefon.com"
                  className="w-full border py-2.5 pr-3 pl-9 text-sm outline-none transition focus:ring-2"
                  style={{
                    backgroundColor: 'var(--bg-page)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)',
                    color: 'var(--text-primary)'
                  }}
                />
              </div>
            </div>

            <div>
              <label htmlFor="password" className="mb-1.5 block text-sm font-medium">
                Şifre
              </label>
              <div className="relative">
                <Lock
                  className="pointer-events-none absolute top-1/2 left-3 h-4 w-4 -translate-y-1/2"
                  style={{ color: 'var(--text-secondary)' }}
                />
                <input
                  id="password"
                  name="password"
                  type={showPassword ? 'text' : 'password'}
                  autoComplete="current-password"
                  required
                  minLength={6}
                  maxLength={128}
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  placeholder="••••••••"
                  className="w-full border py-2.5 pr-10 pl-9 text-sm outline-none transition focus:ring-2"
                  style={{
                    backgroundColor: 'var(--bg-page)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)',
                    color: 'var(--text-primary)'
                  }}
                />
                <button
                  type="button"
                  aria-label={showPassword ? 'Şifreyi gizle' : 'Şifreyi göster'}
                  onClick={() => setShowPassword((prev) => !prev)}
                  className="absolute top-1/2 right-2.5 -translate-y-1/2 p-1 transition hover:opacity-80"
                  style={{ color: 'var(--text-secondary)' }}
                >
                  {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                </button>
              </div>
            </div>

            <button
              type="submit"
              disabled={submitting}
              className="mt-2 flex w-full cursor-pointer items-center justify-center gap-2 px-4 py-2.5 text-sm font-semibold shadow-xs transition hover:opacity-95 disabled:cursor-not-allowed disabled:opacity-60"
              style={{
                backgroundColor: 'var(--accent-primary)',
                color: 'var(--accent-text)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              {submitting ? 'Oturum açılıyor...' : 'Giriş Yap'}
            </button>
          </form>
        </section>
      </main>

      <footer className="mx-auto w-full max-w-5xl text-center text-xs" style={{ color: 'var(--text-secondary)' }}>
        B2B Telefon Sipariş &amp; Bayi Yönetim Sistemi • Güvenli Oturum Altyapısı
      </footer>
    </div>
  );
}
