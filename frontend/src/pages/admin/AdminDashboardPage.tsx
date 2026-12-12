import { useCallback, useEffect, useState } from 'react';
import {
  AlertCircle,
  Banknote,
  Building2,
  CheckCircle2,
  Clock,
  Package,
  PackageCheck,
  RefreshCw,
  ShoppingBag,
  Truck
} from 'lucide-react';
import { SalesTrendChart } from '../../components/admin/SalesTrendChart';
import { StatusDistributionChart } from '../../components/admin/StatusDistributionChart';
import { apiFetch, ApiError } from '../../services/apiClient';
import type { AdminDashboardDto } from '../../types/admin';
import { formatCurrencyTRY, formatDateTR, getOrderStatusTone } from '../../utils/formatters';

export function AdminDashboardPage() {
  const [data, setData] = useState<AdminDashboardDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadDashboard = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await apiFetch<AdminDashboardDto>('/api/admin/dashboard');
      setData(res);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Dashboard verileri yüklenemedi.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadDashboard();
  }, [loadDashboard]);

  if (loading && !data) {
    return (
      <div className="space-y-6">
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
          {Array.from({ length: 8 }).map((_, idx) => (
            <div
              key={idx}
              className="h-28 animate-pulse border p-5"
              style={{
                backgroundColor: 'var(--bg-surface)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-card)'
              }}
            />
          ))}
        </div>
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
      label: 'Toplam Ürün',
      value: data.totalProducts.toString(),
      hint: 'Katalogdaki tüm ürünler',
      icon: Package
    },
    {
      label: 'Aktif Ürün',
      value: data.activeProducts.toString(),
      hint: 'Bayi satışına açık ürünler',
      icon: PackageCheck
    },
    {
      label: 'Toplam Bayi',
      value: data.totalDealers.toString(),
      hint: `${data.activeDealers} aktif bayi hesabı`,
      icon: Building2
    },
    {
      label: 'Yeni Sipariş',
      value: data.newOrders.toString(),
      hint: 'Henüz işleme alınmayanlar',
      icon: ShoppingBag
    },
    {
      label: 'Onay Bekleyen',
      value: data.pendingApprovalOrders.toString(),
      hint: 'Yönetici onayı bekleyenler',
      icon: Clock
    },
    {
      label: 'Hazırlanan Sipariş',
      value: data.preparingOrders.toString(),
      hint: `${data.approvedOrders} onaylı sipariş hazır bekliyor`,
      icon: CheckCircle2
    },
    {
      label: 'Kargoya Verilen',
      value: data.shippedOrders.toString(),
      hint: `${data.completedOrders} sipariş teslim edildi`,
      icon: Truck
    },
    {
      label: 'Toplam Sipariş Tutarı',
      value: formatCurrencyTRY(data.totalOrderAmount),
      hint: `Tamamlanan: ${formatCurrencyTRY(data.completedOrderAmount)}`,
      icon: Banknote
    }
  ];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-lg font-bold sm:text-xl">Genel Sistem Özeti</h2>
          <p className="text-xs sm:text-sm" style={{ color: 'var(--text-secondary)' }}>
            Ürün, bayi, sipariş hacmi ve sevkiyat metrikleri anlık olarak izlenir.
          </p>
        </div>

        <button
          type="button"
          onClick={() => void loadDashboard()}
          disabled={loading}
          className="inline-flex cursor-pointer items-center gap-2 border px-3.5 py-2 text-xs font-semibold transition hover:opacity-85 disabled:opacity-60"
          style={{
            backgroundColor: 'var(--bg-surface)',
            borderColor: 'var(--border-color)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <RefreshCw className={`h-3.5 w-3.5 ${loading ? 'animate-spin' : ''}`} />
          Yenile
        </button>
      </div>

      {/* 8 KPI Kartı */}
      <section className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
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
              <p className="mt-3 text-xl font-extrabold tracking-tight sm:text-2xl">{card.value}</p>
              <p className="mt-1 text-[11px]" style={{ color: 'var(--text-secondary)' }}>
                {card.hint}
              </p>
            </div>
          );
        })}
      </section>

      {/* 2 Grafik Bölümü */}
      <section className="grid grid-cols-1 gap-5 xl:grid-cols-2">
        <StatusDistributionChart items={data.statusDistribution} />
        <SalesTrendChart points={data.dailySalesTrend} />
      </section>

      {/* Son Siparişler Tablosu */}
      <section
        className="border shadow-xs"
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
            <h3 className="text-base font-bold">Son Siparişler</h3>
            <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
              En güncel 10 bayi siparişi ve sevkiyat durumu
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
            {data.recentOrders.length} kayıt
          </span>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full min-w-[740px] text-left text-sm">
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
                <th className="px-4 py-3">Bayi</th>
                <th className="px-4 py-3">Tarih</th>
                <th className="px-4 py-3 text-center">Kalem</th>
                <th className="px-4 py-3">Durum</th>
                <th className="px-4 py-3">Kargo</th>
                <th className="px-5 py-3 text-right">Tutar</th>
              </tr>
            </thead>
            <tbody>
              {data.recentOrders.length === 0 ? (
                <tr>
                  <td
                    colSpan={7}
                    className="px-5 py-8 text-center text-sm"
                    style={{ color: 'var(--text-secondary)' }}
                  >
                    Henüz sipariş kaydı bulunmuyor.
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
                      <td className="px-5 py-3 font-semibold">{order.orderNumber}</td>
                      <td className="px-4 py-3">{order.dealerCompanyName}</td>
                      <td className="px-4 py-3 text-xs" style={{ color: 'var(--text-secondary)' }}>
                        {formatDateTR(order.createdAt)}
                      </td>
                      <td className="px-4 py-3 text-center">{order.itemCount}</td>
                      <td className="px-4 py-3">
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
                      <td className="px-4 py-3 text-xs" style={{ color: 'var(--text-secondary)' }}>
                        {order.cargoCompanyName ? (
                          <div>
                            <p className="font-medium" style={{ color: 'var(--text-primary)' }}>
                              {order.cargoCompanyName}
                            </p>
                            <p>{order.trackingNumber}</p>
                          </div>
                        ) : (
                          '—'
                        )}
                      </td>
                      <td className="px-5 py-3 text-right font-bold">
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
