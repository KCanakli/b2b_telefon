import { useState } from 'react';
import { NavLink, Outlet, useLocation } from 'react-router-dom';
import {
  Building2,
  LayoutDashboard,
  LogOut,
  Menu,
  Package,
  Shield,
  ShoppingCart,
  Smartphone,
  Tags,
  Truck,
  X
} from 'lucide-react';
import { useAuth } from '../../contexts/AuthContext';
import { ThemeSwitcher } from '../ThemeSwitcher';

const NAV_ITEMS = [
  { to: '/admin', label: 'Dashboard', icon: LayoutDashboard, end: true },
  { to: '/admin/dealers', label: 'Bayiler', icon: Building2, end: false },
  { to: '/admin/products', label: 'Ürünler', icon: Package, end: false },
  { to: '/admin/brands', label: 'Markalar & Kategoriler', icon: Tags, end: false },
  { to: '/admin/orders', label: 'Siparişler', icon: ShoppingCart, end: false },
  { to: '/admin/shipments', label: 'Kargo Takip', icon: Truck, end: false }
];

export function AdminLayout() {
  const { user, logout } = useAuth();
  const [drawerOpen, setDrawerOpen] = useState(false);
  const location = useLocation();

  const currentNav =
    NAV_ITEMS.find((item) => (item.end ? location.pathname === item.to : location.pathname.startsWith(item.to))) ??
    NAV_ITEMS[0];

  return (
    <div className="flex min-h-screen">
      {/* Mobil drawer arka plan */}
      {drawerOpen && (
        <div
          className="fixed inset-0 z-40 bg-black/45 lg:hidden"
          onClick={() => setDrawerOpen(false)}
        />
      )}

      {/* Sol Sabit / Kayan Menü */}
      <aside
        className={`fixed inset-y-0 left-0 z-50 flex w-64 flex-col border-r transition-transform duration-200 lg:static lg:translate-x-0 ${
          drawerOpen ? 'translate-x-0' : '-translate-x-full'
        }`}
        style={{
          backgroundColor: 'var(--bg-sidebar)',
          borderColor: 'var(--sidebar-border)',
          color: 'var(--text-sidebar)'
        }}
      >
        <div
          className="flex h-16 items-center justify-between border-b px-4"
          style={{ borderColor: 'var(--sidebar-border)' }}
        >
          <div className="flex items-center gap-2.5">
            <div
              className="flex h-9 w-9 items-center justify-center"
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
              <p className="text-[11px]" style={{ color: 'var(--text-sidebar-muted)' }}>
                Yönetim Merkezi
              </p>
            </div>
          </div>

          <button
            type="button"
            aria-label="Menüyü kapat"
            onClick={() => setDrawerOpen(false)}
            className="p-1.5 lg:hidden"
            style={{ color: 'var(--text-sidebar-muted)' }}
          >
            <X className="h-5 w-5" />
          </button>
        </div>

        <nav className="flex-1 space-y-1 p-3">
          {NAV_ITEMS.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.end}
                onClick={() => setDrawerOpen(false)}
                className="flex items-center gap-3 px-3 py-2.5 text-sm font-medium transition"
                style={({ isActive }) => ({
                  backgroundColor: isActive ? 'var(--sidebar-active-bg)' : 'transparent',
                  color: isActive ? 'var(--sidebar-active-text)' : 'var(--text-sidebar-muted)',
                  borderLeft: isActive ? 'var(--sidebar-active-border)' : '3px solid transparent',
                  borderRadius: 'var(--radius-btn)',
                  fontWeight: isActive ? 600 : 500
                })}
              >
                <Icon className="h-4 w-4 shrink-0" />
                <span>{item.label}</span>
              </NavLink>
            );
          })}
        </nav>

        <div
          className="border-t p-4 text-xs"
          style={{ borderColor: 'var(--sidebar-border)', color: 'var(--text-sidebar-muted)' }}
        >
          <div className="flex items-center gap-1.5 font-semibold" style={{ color: 'var(--text-sidebar)' }}>
            <Shield className="h-3.5 w-3.5" style={{ color: 'var(--accent-primary)' }} />
            <span>Admin Oturumu</span>
          </div>
          <p className="mt-1 truncate">{user?.fullName}</p>
          <p className="truncate opacity-80">{user?.email}</p>
        </div>
      </aside>

      {/* Sağ Ana İçerik */}
      <div className="flex min-w-0 flex-1 flex-col">
        <header
          className="b2b-sticky-header sticky top-0 z-30 flex h-16 items-center justify-between gap-3 border-b px-4 backdrop-blur-sm sm:px-6"
          style={{
            backgroundColor: 'var(--bg-header)',
            borderColor: 'var(--border-color)',
            boxShadow: 'var(--header-shadow)'
          }}
        >
          <div className="flex min-w-0 items-center gap-3">
            <button
              type="button"
              aria-label="Menüyü aç"
              onClick={() => setDrawerOpen(true)}
              className="shrink-0 border p-2 lg:hidden"
              style={{
                backgroundColor: 'var(--bg-muted)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              <Menu className="h-4 w-4" />
            </button>
            <div className="min-w-0">
              <h1 className="truncate text-base font-bold sm:text-lg">{currentNav.label}</h1>
            </div>
          </div>

          <div className="flex items-center gap-2 sm:gap-3">
            <ThemeSwitcher />
            <button
              type="button"
              onClick={() => void logout()}
              className="inline-flex cursor-pointer items-center gap-1.5 border px-3 py-1.5 text-xs font-semibold transition hover:opacity-85"
              style={{
                backgroundColor: 'var(--bg-muted)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              <LogOut className="h-3.5 w-3.5" />
              <span className="hidden sm:inline">Çıkış Yap</span>
            </button>
          </div>
        </header>

        <main className="mx-auto w-full max-w-7xl flex-1 p-4 sm:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
