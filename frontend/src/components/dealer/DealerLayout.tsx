import { useState } from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import {
  Building2,
  ClipboardList,
  LayoutDashboard,
  LogOut,
  Menu,
  Package,
  ShoppingCart,
  Smartphone,
  X
} from 'lucide-react';
import { useAuth } from '../../contexts/AuthContext';
import { useCart } from '../../contexts/CartContext';
import { ThemeSwitcher } from '../ThemeSwitcher';

const DEALER_NAV = [
  { to: '/dealer', label: 'Dashboard', icon: LayoutDashboard, end: true },
  { to: '/dealer/products', label: 'Ürün Kataloğu', icon: Package, end: false },
  { to: '/dealer/cart', label: 'Sepetim', icon: ShoppingCart, end: false },
  { to: '/dealer/orders', label: 'Siparişlerim', icon: ClipboardList, end: false }
];

export function DealerLayout() {
  const { user, logout } = useAuth();
  const { cart } = useCart();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  return (
    <div className="flex min-h-screen flex-col">
      <header
        className="b2b-sticky-header sticky top-0 z-30 border-b backdrop-blur-sm"
        style={{
          backgroundColor: 'var(--bg-header)',
          borderColor: 'var(--border-color)',
          boxShadow: 'var(--header-shadow)'
        }}
      >
        <div className="mx-auto flex max-w-7xl items-center justify-between gap-3 px-4 py-3 sm:px-6">
          <div className="flex items-center gap-3">
            <button
              type="button"
              aria-label="Bayi menüsünü aç/kapat"
              onClick={() => setMobileMenuOpen((prev) => !prev)}
              className="border p-2 md:hidden"
              style={{
                backgroundColor: 'var(--bg-muted)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              {mobileMenuOpen ? <X className="h-4 w-4" /> : <Menu className="h-4 w-4" />}
            </button>

            <div className="flex items-center gap-2.5">
              <div
                className="flex h-9 w-9 shrink-0 items-center justify-center"
                style={{
                  backgroundColor: 'var(--accent-primary)',
                  color: 'var(--accent-text)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                <Smartphone className="h-5 w-5" />
              </div>
              <div className="min-w-0">
                <div className="flex flex-wrap items-center gap-2">
                  <h1 className="truncate text-sm font-bold sm:text-base">
                    {user?.companyName ?? 'Bayi Portalı'}
                  </h1>
                  <span
                    className="inline-flex items-center gap-1 px-2 py-0.5 text-[11px] font-semibold"
                    style={{
                      backgroundColor: 'var(--accent-soft)',
                      color: 'var(--accent-primary)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  >
                    <Building2 className="h-3 w-3" />
                    Bayi
                  </span>
                </div>
                <p className="truncate text-[11px]" style={{ color: 'var(--text-secondary)' }}>
                  {user?.fullName} • {user?.email}
                </p>
              </div>
            </div>
          </div>

          {/* Masaüstü Yatay Menü */}
          <nav className="hidden items-center gap-1 md:flex">
            {DEALER_NAV.map((item) => {
              const Icon = item.icon;
              return (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.end}
                  className="inline-flex items-center gap-1.5 px-3 py-2 text-xs font-semibold transition"
                  style={({ isActive }) => ({
                    backgroundColor: isActive ? 'var(--accent-soft)' : 'transparent',
                    color: isActive ? 'var(--accent-primary)' : 'var(--text-secondary)',
                    borderRadius: 'var(--radius-btn)'
                  })}
                >
                  <Icon className="h-3.5 w-3.5" />
                  <span>{item.label}</span>
                  {item.to === '/dealer/cart' && cart.totalItemCount > 0 && (
                    <span
                      className="px-1.5 py-0.5 text-[10px] font-bold leading-none"
                      style={{
                        backgroundColor: 'var(--accent-primary)',
                        color: 'var(--accent-text)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      {cart.totalItemCount}
                    </span>
                  )}
                </NavLink>
              );
            })}
          </nav>

          <div className="flex items-center gap-2">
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
        </div>

        {/* Mobil Açılır Menü */}
        {mobileMenuOpen && (
          <nav
            className="space-y-1 border-t px-4 py-3 md:hidden"
            style={{ borderColor: 'var(--border-color)' }}
          >
            {DEALER_NAV.map((item) => {
              const Icon = item.icon;
              return (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.end}
                  onClick={() => setMobileMenuOpen(false)}
                  className="flex items-center gap-2.5 px-3 py-2 text-sm font-semibold"
                  style={({ isActive }) => ({
                    backgroundColor: isActive ? 'var(--accent-soft)' : 'transparent',
                    color: isActive ? 'var(--accent-primary)' : 'var(--text-secondary)',
                    borderRadius: 'var(--radius-btn)'
                  })}
                >
                  <Icon className="h-4 w-4" />
                  <span>{item.label}</span>
                  {item.to === '/dealer/cart' && cart.totalItemCount > 0 && (
                    <span
                      className="ml-auto px-2 py-0.5 text-xs font-bold leading-none"
                      style={{
                        backgroundColor: 'var(--accent-primary)',
                        color: 'var(--accent-text)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      {cart.totalItemCount}
                    </span>
                  )}
                </NavLink>
              );
            })}
          </nav>
        )}
      </header>

      <main className="mx-auto w-full max-w-7xl flex-1 px-4 pt-5 pb-24 sm:px-6 md:py-6">
        <Outlet />
      </main>

      {/* Mobil Alt Sabit Navigasyon Barı (Yalnızca Dikey/Küçük Ekranlar) */}
      <nav
        aria-label="Mobil alt menü"
        className="b2b-mobile-bottom-nav fixed inset-x-0 bottom-0 z-30 grid grid-cols-4 border-t md:hidden"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          paddingBottom: 'env(safe-area-inset-bottom)'
        }}
      >
        {DEALER_NAV.map((item) => {
          const Icon = item.icon;
          const shortLabel =
            item.to === '/dealer/products'
              ? 'Katalog'
              : item.to === '/dealer/orders'
                ? 'Siparişler'
                : item.label;
          return (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.end}
              className="relative flex flex-col items-center justify-center gap-0.5 py-2 text-[11px] font-semibold"
              style={({ isActive }) => ({
                color: isActive ? 'var(--accent-primary)' : 'var(--text-secondary)'
              })}
            >
              <div className="relative">
                <Icon className="h-4 w-4" />
                {item.to === '/dealer/cart' && cart.totalItemCount > 0 && (
                  <span
                    className="absolute -top-1.5 -right-2.5 flex min-w-4 items-center justify-center rounded-full px-1 text-[9px] font-bold leading-4"
                    style={{
                      backgroundColor: 'var(--accent-primary)',
                      color: 'var(--accent-text)'
                    }}
                  >
                    {cart.totalItemCount > 99 ? '99+' : cart.totalItemCount}
                  </span>
                )}
              </div>
              <span className="truncate">{shortLabel}</span>
            </NavLink>
          );
        })}
      </nav>
    </div>
  );
}
