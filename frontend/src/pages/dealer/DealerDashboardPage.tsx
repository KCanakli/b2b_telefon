import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertCircle,
  CheckCircle2,
  Clock,
  ExternalLink,
  Package,
  PackageCheck,
  RefreshCw,
  ShoppingBag,
  Truck
} from 'lucide-react';
import { apiFetch, ApiError } from '../../services/apiClient';
import type { DealerDashboardDto } from '../../types/dealer';
import { formatCurrencyTRY, formatDateTR, getOrderStatusTone } from '../../utils/formatters';

export function DealerDashboardPage() {
  const [data, setData] = useState<DealerDashboardDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadDashboard = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await apiFetch<DealerDashboardDto>('/api/dealer/dashboard');
      setData(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Bayi dashboard verileri yüklenemedi.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadDashboard();
  }, [loadDashboard]);

  if (loading && !data) {
    return (
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-5">
        {Array.from({ length: 5 }).map((_, idx) => (
          <div
            key={idx}
            className="h-28 animate-pulse border"
            style={{
              backgroundColor: 'var(--bg-surface)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-card)'
            }}
          />
        ))}
      </div>
    );
  }

  if (error && !data) {
    return (
      <div
        className="flex flex-col items-start gap-3 border p-6"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div className="flex items-center gap-2 text-red-600">
          <AlertCircle className="h-5 w-5" />
          <span className="font-semibold">{error}</span>
        </div>
        <button
          type="button"
          onClick={() => void loadDashboard()}
          className="cursor-pointer px-4 py-2 text-xs font-semibold"
          style={{
            backgroundColor: 'var(--accent-primary)',
            color: 'var(--accent-text)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          Tekrar Dene
        </button>
      </div>
    );
  }

  if (!data) return null;

  const kpiCards = [
    {
      label: 'Toplam Sipariş',
      value: data.totalOrders,
      hint: `${data.openOrdersCount} tamamlanmamış sipariş`,
      icon: ShoppingBag
    },
    {
      label: 'Bekleyen Sipariş',
      value: data.pendingOrders,
      hint: 'Yeni / Onay aşamasında',
      icon: Clock
    },
    {
      label: 'Hazırlanan Sipariş',
      value: data.preparingOrders,
      hint: 'Depoda paketleniyor',
      icon: PackageCheck
    },
    {
      label: 'Kargodaki Sipariş',
      value: data.shippedOrders,
      hint: 'Teslimat sürecinde',
      icon: Truck
    },
    {
      label: 'Tamamlanan Sipariş',
      value: data.completedOrders,
      hint: 'Teslim edildi',
      icon: CheckCircle2
    }
  ];

  return (
    <div className="space-y-6">
      {/* Karşılama & CTA Bandı */}
      <section
        className="flex flex-wrap items-center justify-between gap-4 border p-5 shadow-xs sm:p-6"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div>
          <h2 className="text-lg font-bold sm:text-xl">{data.companyName}</h2>
          <p className="mt-1 text-xs sm:text-sm" style={{ color: 'var(--text-secondary)' }}>
            {data.city ? `${data.city} • ` : ''}
            Aktif dönem sipariş tutarınız:{' '}
            <strong style={{ color: 'var(--accent-primary)' }}>
              {formatCurrencyTRY(data.totalOrderAmount)}
            </strong>
            {data.cancelledOrders > 0 ? ` • ${data.cancelledOrders} iptal edilen sipariş` : ''}
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => void loadDashboard()}
            disabled={loading}
            className="inline-flex cursor-pointer items-center gap-1.5 border px-3 py-2 text-xs font-semibold transition hover:opacity-85"
            style={{
              backgroundColor: 'var(--bg-muted)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-btn)'
            }}
          >
            <RefreshCw className={`h-3.5 w-3.5 ${loading ? 'animate-spin' : ''}`} />
            Yenile
          </button>

          <Link
            to="/dealer/products"
            className="inline-flex items-center gap-2 px-4 py-2 text-xs font-semibold shadow-xs transition hover:opacity-90"
            style={{
              backgroundColor: 'var(--accent-primary)',
              color: 'var(--accent-text)',
              borderRadius: 'var(--radius-btn)'
            }}
          >
            <Package className="h-4 w-4" />
            Ürün Kataloğuna Git
          </Link>
        </div>
      </section>

      {/* 5 Ana Bayi KPI Kartı */}
      <section className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-5">
        {kpiCards.map((card) => {
          const Icon = card.icon;
          return (
            <div
              key={card.label}
              className="flex flex-col justify-between border p-5 shadow-xs"
              style={{
                backgroundColor: 'var(--bg-surface)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-card)'
              }}
            >
              <div className="flex items-start justify-between gap-2">
                <span className="text-xs font-semibold" style={{ color: 'var(--text-secondary)' }}>
                  {card.label}
                </span>
                <div
                  className="flex h-8 w-8 shrink-0 items-center justify-center"
                  style={{
                    backgroundColor: 'var(--accent-soft)',
                    color: 'var(--accent-primary)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  <Icon className="h-4 w-4" />
                </div>
              </div>
              <p className="mt-3 text-2xl font-extrabold tracking-tight">{card.value}</p>
              <p className="mt-1 text-[11px]" style={{ color: 'var(--text-secondary)' }}>
                {card.hint}
              </p>
            </div>
          );
        })}
      </section>

      {/* Son Siparişlerim Tablosu */}
      <section
        className="overflow-hidden border shadow-xs"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div
          className="flex flex-wrap items-center justify-between gap-2 border-b px-5 py-4"
          style={{ borderColor: 'var(--border-color)' }}
        >
          <div>
            <h3 className="text-base font-bold">Son Siparişlerim</h3>
            <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
              Tamamlanmamış siparişleriniz ve güncel kargo takip bilgileri
            </p>
          </div>
          <span
            className="px-2.5 py-1 text-xs font-semibold"
            style={{
              backgroundColor: 'var(--bg-muted)',
              color: 'var(--text-secondary)',
              borderRadius: 'var(--radius-btn)'
            }}
          >
            {data.recentOrders.length} sipariş
          </span>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full min-w-[760px] text-left text-sm">
            <thead>
              <tr
                className="border-b text-xs font-semibold"
                style={{
                  backgroundColor: 'var(--bg-muted)',
                  borderColor: 'var(--border-color)',
                  color: 'var(--text-secondary)'
                }}
              >
                <th className="px-5 py-3">Sipariş No</th>
                <th className="px-4 py-3">Tarih</th>
                <th className="px-4 py-3 text-center">Kalem</th>
                <th className="px-4 py-3">Durum</th>
                <th className="px-4 py-3">Kargo &amp; Takip</th>
                <th className="px-5 py-3 text-right">Tutar</th>
              </tr>
            </thead>
            <tbody>
              {data.recentOrders.length === 0 ? (
                <tr>
                  <td
                    colSpan={6}
                    className="px-5 py-8 text-center text-sm"
                    style={{ color: 'var(--text-secondary)' }}
                  >
                    Henüz sipariş kaydınız bulunmuyor.
                  </td>
                </tr>
              ) : (
                data.recentOrders.map((order) => {
                  const tone = getOrderStatusTone(order.statusCode);
                  return (
                    <tr
                      key={order.id}
                      className="border-b last:border-b-0"
                      style={{ borderColor: 'var(--border-color)' }}
                    >
                      <td className="px-5 py-3.5">
                        <div className="flex items-center gap-2">
                          <span className="font-semibold">{order.orderNumber}</span>
                          {order.isOpen && (
                            <span
                              className="px-1.5 py-0.5 text-[10px] font-bold"
                              style={{
                                backgroundColor: 'var(--accent-soft)',
                                color: 'var(--accent-primary)',
                                borderRadius: 'var(--radius-btn)'
                              }}
                            >
                              Açık
                            </span>
                          )}
                        </div>
                      </td>
                      <td className="px-4 py-3.5 text-xs" style={{ color: 'var(--text-secondary)' }}>
                        {formatDateTR(order.createdAt)}
                      </td>
                      <td className="px-4 py-3.5 text-center">{order.itemCount}</td>
                      <td className="px-4 py-3.5">
                        <span
                          className="inline-flex items-center px-2.5 py-0.5 text-xs font-semibold"
                          style={{
                            color: tone.color,
                            backgroundColor: tone.bg,
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          {order.statusLabel}
                        </span>
                      </td>
                      <td className="px-4 py-3.5 text-xs">
                        {order.cargoCompanyName && order.trackingNumber ? (
                          <div className="flex flex-wrap items-center gap-2">
                            <span className="font-medium">{order.cargoCompanyName}:</span>
                            <span className="font-mono" style={{ color: 'var(--text-secondary)' }}>
                              {order.trackingNumber}
                            </span>
                            {order.trackingUrl && (
                              <a
                                href={order.trackingUrl}
                                target="_blank"
                                rel="noopener noreferrer"
                                className="inline-flex items-center gap-1 font-semibold hover:underline"
                                style={{ color: 'var(--accent-primary)' }}
                              >
                                Takip Et
                                <ExternalLink className="h-3 w-3" />
                              </a>
                            )}
                          </div>
                        ) : (
                          <span style={{ color: 'var(--text-secondary)' }}>—</span>
                        )}
                      </td>
                      <td className="px-5 py-3.5 text-right font-bold">
                        {formatCurrencyTRY(order.totalAmount)}
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
