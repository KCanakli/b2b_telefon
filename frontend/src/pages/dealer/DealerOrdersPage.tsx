import { useCallback, useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import {
  AlertCircle,
  CheckCircle2,
  ChevronLeft,
  ChevronRight,
  ExternalLink,
  Eye,
  Search
} from 'lucide-react';
import { OrderDetailModal } from '../../components/orders/OrderDetailModal';
import { apiFetch, ApiError } from '../../services/apiClient';
import type { PagedResult } from '../../types/catalog';
import type { DealerOrderGroup, OrderListItemDto } from '../../types/orders';
import { formatCurrencyTRY, formatDateTR, getOrderStatusTone } from '../../utils/formatters';

const DEALER_GROUPS: { key: DealerOrderGroup; label: string }[] = [
  { key: 'all', label: 'Tüm Siparişler' },
  { key: 'new', label: 'Yeni Siparişler' },
  { key: 'preparing', label: 'Hazırlanan Siparişler' },
  { key: 'shipped', label: 'Kargoya Verilenler' },
  { key: 'completed', label: 'Tamamlananlar' },
  { key: 'cancelled', label: 'İptal Edilenler' }
];

interface LocationState {
  createdOrderNumber?: string;
  createdOrderId?: string;
}

export function DealerOrdersPage() {
  const location = useLocation();
  const state = (location.state as LocationState | null) ?? null;

  const [group, setGroup] = useState<DealerOrderGroup>('all');
  const [onlyOpen, setOnlyOpen] = useState(false);
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState<20 | 50 | 100>(20);

  const [ordersPage, setOrdersPage] = useState<PagedResult<OrderListItemDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [selectedOrderId, setSelectedOrderId] = useState<string | null>(null);
  const [bannerOrderNo, setBannerOrderNo] = useState<string | null>(state?.createdOrderNumber ?? null);

  const loadOrders = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const params = new URLSearchParams();
      params.set('group', group);
      params.set('page', String(page));
      params.set('pageSize', String(pageSize));
      if (onlyOpen) params.set('onlyOpen', 'true');
      if (search.trim()) params.set('search', search.trim());

      const data = await apiFetch<PagedResult<OrderListItemDto>>(
        `/api/dealer/orders?${params.toString()}`
      );
      setOrdersPage(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Siparişler yüklenemedi.');
    } finally {
      setLoading(false);
    }
  }, [group, onlyOpen, search, page, pageSize]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void loadOrders();
    }, 200);
    return () => window.clearTimeout(timer);
  }, [loadOrders]);

  const items = ordersPage?.items ?? [];

  return (
    <div className="space-y-5">
      <div>
        <h2 className="text-lg font-bold sm:text-xl">Siparişlerim</h2>
        <p className="text-xs sm:text-sm" style={{ color: 'var(--text-secondary)' }}>
          Tüm sipariş gruplarınızı takip edin, tamamlanmamış siparişlerinizi ve kargo durumlarını inceleyin.
        </p>
      </div>

      {bannerOrderNo && (
        <div
          role="status"
          className="flex flex-wrap items-center justify-between gap-2 border px-4 py-3 text-xs font-semibold shadow-xs"
          style={{
            backgroundColor: 'var(--accent-soft)',
            borderColor: 'var(--accent-primary)',
            color: 'var(--accent-primary)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <div className="flex items-center gap-2">
            <CheckCircle2 className="h-4 w-4 shrink-0" />
            <span>
              <strong>{bannerOrderNo}</strong> numaralı siparişiniz başarıyla oluşturuldu.
            </span>
          </div>
          <button
            type="button"
            onClick={() => setBannerOrderNo(null)}
            className="cursor-pointer underline"
          >
            Kapat
          </button>
        </div>
      )}

      {/* 6 Zorunlu Grup Sekmesi (Mobilde Yatay Kaydırmalı) */}
      <div className="b2b-scroll-chips flex flex-nowrap gap-2 overflow-x-auto pb-1 md:flex-wrap md:overflow-visible md:pb-0">
        {DEALER_GROUPS.map((g) => {
          const active = group === g.key;
          return (
            <button
              key={g.key}
              type="button"
              onClick={() => {
                setGroup(g.key);
                setPage(1);
              }}
              className="shrink-0 cursor-pointer border px-3.5 py-2 text-xs font-semibold transition"
              style={{
                backgroundColor: active ? 'var(--accent-primary)' : 'var(--bg-surface)',
                color: active ? 'var(--accent-text)' : 'var(--text-primary)',
                borderColor: active ? 'var(--accent-primary)' : 'var(--border-color)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              {g.label}
            </button>
          );
        })}
      </div>

      {/* Arama & Tamamlanmamış Filtresi */}
      <div
        className="flex flex-wrap items-center justify-between gap-3 border p-4"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div className="relative min-w-[220px] flex-1">
          <Search
            className="pointer-events-none absolute top-1/2 left-3 h-4 w-4 -translate-y-1/2"
            style={{ color: 'var(--text-secondary)' }}
          />
          <input
            type="text"
            value={search}
            onChange={(e) => {
              setSearch(e.target.value);
              setPage(1);
            }}
            placeholder="Sipariş no, takip no veya ürün kodu/adı ara..."
            className="w-full border py-2 pr-3 pl-9 text-sm outline-none"
            style={{
              backgroundColor: 'var(--bg-page)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-btn)'
            }}
          />
        </div>

        <label className="inline-flex cursor-pointer items-center gap-2 text-xs font-semibold">
          <input
            type="checkbox"
            checked={onlyOpen}
            onChange={(e) => {
              setOnlyOpen(e.target.checked);
              setPage(1);
            }}
          />
          <span>Sadece Tamamlanmamış Siparişler</span>
        </label>

        <select
          aria-label="Sayfa başına sipariş"
          value={pageSize}
          onChange={(e) => {
            setPageSize(Number(e.target.value) as 20 | 50 | 100);
            setPage(1);
          }}
          className="border px-2.5 py-2 text-xs font-semibold outline-none"
          style={{
            backgroundColor: 'var(--bg-page)',
            borderColor: 'var(--border-color)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <option value={20}>20 / sayfa</option>
          <option value={50}>50 / sayfa</option>
          <option value={100}>100 / sayfa</option>
        </select>
      </div>

      {error && (
        <div className="flex items-center gap-2 border border-red-300 bg-red-50 px-4 py-3 text-sm text-red-700">
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {/* Sipariş Listesi (Mobilde Kartlar, Tablet/Masaüstünde Tablo) */}
      <div
        className="overflow-hidden border shadow-xs"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        {/* Mobil Kart Görünümü */}
        <div className="divide-y md:hidden" style={{ borderColor: 'var(--border-color)' }}>
          {loading && items.length === 0 ? (
            <p className="p-6 text-center text-sm" style={{ color: 'var(--text-secondary)' }}>
              Siparişler yükleniyor...
            </p>
          ) : items.length === 0 ? (
            <p className="p-6 text-center text-sm" style={{ color: 'var(--text-secondary)' }}>
              Bu grupta sipariş bulunamadı.
            </p>
          ) : (
            items.map((order) => {
              const tone = getOrderStatusTone(order.statusCode);
              return (
                <div key={order.id} className="space-y-2.5 p-4">
                  <div className="flex items-start justify-between gap-2">
                    <div>
                      <div className="flex items-center gap-1.5">
                        <span className="text-sm font-bold">{order.orderNumber}</span>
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
                      <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
                        {formatDateTR(order.createdAt)} • {order.itemCount} kalem
                      </p>
                    </div>

                    <span
                      className="shrink-0 px-2.5 py-0.5 text-xs font-semibold"
                      style={{
                        color: tone.color,
                        backgroundColor: tone.bg,
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      {order.statusLabel}
                    </span>
                  </div>

                  {order.cargoCompanyName && order.trackingNumber && (
                    <div className="flex flex-wrap items-center gap-1.5 text-xs">
                      <span className="font-semibold">{order.cargoCompanyName}:</span>
                      <span className="font-mono" style={{ color: 'var(--text-secondary)' }}>
                        {order.trackingNumber}
                      </span>
                      {order.trackingUrl && (
                        <a
                          href={order.trackingUrl}
                          target="_blank"
                          rel="noopener noreferrer"
                          className="inline-flex items-center gap-0.5 font-semibold underline"
                          style={{ color: 'var(--accent-primary)' }}
                        >
                          Takip Et
                          <ExternalLink className="h-3 w-3" />
                        </a>
                      )}
                    </div>
                  )}

                  <div className="flex items-center justify-between pt-1">
                    <span className="text-base font-extrabold" style={{ color: 'var(--accent-primary)' }}>
                      {formatCurrencyTRY(order.totalAmount)}
                    </span>
                    <button
                      type="button"
                      onClick={() => setSelectedOrderId(order.id)}
                      className="inline-flex cursor-pointer items-center gap-1.5 border px-3 py-1.5 text-xs font-semibold"
                      style={{
                        backgroundColor: 'var(--bg-muted)',
                        borderColor: 'var(--border-color)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      <Eye className="h-3.5 w-3.5" />
                      İncele
                    </button>
                  </div>
                </div>
              );
            })
          )}
        </div>

        <div className="hidden overflow-x-auto md:block">
          <table className="w-full min-w-[780px] text-left text-sm">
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
                <th className="px-4 py-3 text-right">Tutar</th>
                <th className="px-5 py-3 text-right">Detay</th>
              </tr>
            </thead>
            <tbody>
              {loading && items.length === 0 ? (
                <tr>
                  <td colSpan={7} className="px-5 py-8 text-center" style={{ color: 'var(--text-secondary)' }}>
                    Siparişler yükleniyor...
                  </td>
                </tr>
              ) : items.length === 0 ? (
                <tr>
                  <td colSpan={7} className="px-5 py-8 text-center" style={{ color: 'var(--text-secondary)' }}>
                    Bu grupta sipariş bulunamadı.
                  </td>
                </tr>
              ) : (
                items.map((order) => {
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
                          className="inline-flex px-2.5 py-0.5 text-xs font-semibold"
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
                          <div className="flex flex-wrap items-center gap-1.5">
                            <span className="font-medium">{order.cargoCompanyName}</span>
                            <span className="font-mono" style={{ color: 'var(--text-secondary)' }}>
                              {order.trackingNumber}
                            </span>
                            {order.trackingUrl && (
                              <a
                                href={order.trackingUrl}
                                target="_blank"
                                rel="noopener noreferrer"
                                className="inline-flex items-center gap-0.5 font-semibold hover:underline"
                                style={{ color: 'var(--accent-primary)' }}
                              >
                                Takip
                                <ExternalLink className="h-3 w-3" />
                              </a>
                            )}
                          </div>
                        ) : (
                          <span style={{ color: 'var(--text-secondary)' }}>—</span>
                        )}
                      </td>
                      <td className="px-4 py-3.5 text-right font-bold">
                        {formatCurrencyTRY(order.totalAmount)}
                      </td>
                      <td className="px-5 py-3.5 text-right">
                        <button
                          type="button"
                          onClick={() => setSelectedOrderId(order.id)}
                          className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1.5 text-xs font-semibold"
                          style={{
                            backgroundColor: 'var(--bg-muted)',
                            borderColor: 'var(--border-color)',
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          <Eye className="h-3.5 w-3.5" />
                          İncele
                        </button>
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        {ordersPage && (
          <div
            className="flex flex-wrap items-center justify-between gap-3 border-t px-5 py-3 text-xs"
            style={{ borderColor: 'var(--border-color)', color: 'var(--text-secondary)' }}
          >
            <span>
              Toplam <strong>{ordersPage.totalCount}</strong> sipariş • Sayfa{' '}
              <strong>{ordersPage.page}</strong> / <strong>{Math.max(1, ordersPage.totalPages)}</strong>
            </span>

            <div className="flex items-center gap-1.5">
              <button
                type="button"
                disabled={ordersPage.page <= 1}
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 font-semibold disabled:opacity-50"
                style={{
                  backgroundColor: 'var(--bg-muted)',
                  borderColor: 'var(--border-color)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                <ChevronLeft className="h-3.5 w-3.5" />
                Önceki
              </button>
              <button
                type="button"
                disabled={ordersPage.page >= ordersPage.totalPages}
                onClick={() => setPage((p) => p + 1)}
                className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 font-semibold disabled:opacity-50"
                style={{
                  backgroundColor: 'var(--bg-muted)',
                  borderColor: 'var(--border-color)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                Sonraki
                <ChevronRight className="h-3.5 w-3.5" />
              </button>
            </div>
          </div>
        )}
      </div>

      <OrderDetailModal
        orderId={selectedOrderId}
        scope="dealer"
        onClose={() => setSelectedOrderId(null)}
      />
    </div>
  );
}
