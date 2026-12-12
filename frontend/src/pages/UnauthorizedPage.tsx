import { Link } from 'react-router-dom';
import { ShieldAlert } from 'lucide-react';
import { useAuth } from '../contexts/AuthContext';

export function UnauthorizedPage() {
  const { user } = useAuth();
  const targetPath = user ? (user.role === 'Admin' ? '/admin' : '/dealer') : '/login';

  return (
    <div className="flex min-h-screen items-center justify-center p-4">
      <div
        className="w-full max-w-md border p-8 text-center shadow-sm"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div
          className="mx-auto mb-4 flex h-12 w-12 items-center justify-center"
          style={{
            backgroundColor: 'var(--accent-soft)',
            color: 'var(--accent-primary)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <ShieldAlert className="h-6 w-6" />
        </div>
        <h1 className="text-xl font-bold">Yetkisiz Erişim (403)</h1>
        <p className="mt-2 text-sm" style={{ color: 'var(--text-secondary)' }}>
          Bu ekranı görüntülemek için gerekli rol yetkisine sahip değilsiniz.
        </p>
        <Link
          to={targetPath}
          className="mt-6 inline-flex items-center justify-center px-5 py-2.5 text-sm font-semibold transition hover:opacity-90"
          style={{
            backgroundColor: 'var(--accent-primary)',
            color: 'var(--accent-text)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          Panelime Dön
        </Link>
      </div>
    </div>
  );
}
