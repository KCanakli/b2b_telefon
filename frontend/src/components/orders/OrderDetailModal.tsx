import { useEffect, useState, type FormEvent } from 'react';
import {
  AlertCircle,
  Building2,
  Check,
  Clock,
  Copy,
  ExternalLink,
  Trash2,
  Truck,
  X
} from 'lucide-react';
import { apiFetch, ApiError } from '../../services/apiClient';
import { ORDER_STATUS_OPTIONS, type OrderDetailDto } from '../../types/orders';
import type { CargoCompanyDto } from '../../types/shipments';
import { formatCurrencyTRY, formatDateTR, getOrderStatusTone } from '../../utils/formatters';

interface OrderDetailModalProps {
  orderId: string | null;
  scope: 'admin' | 'dealer';
  onClose: () => void;
  onUpdated?: (updated: OrderDetailDto) => void;
}

function toLocalDateTimeInput(iso?: string): string {
  const d = iso ? new Date(iso) : new Date();
  if (Number.isNaN(d.getTime())) return '';
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

export function OrderDetailModal({ orderId, scope, onClose, onUpdated }: OrderDetailModalProps) {
  const [detail, setDetail] = useState<OrderDetailDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [copiedTracking, setCopiedTracking] = useState(false);

  // Admin durum güncelleme
  const [nextStatus, setNextStatus] = useState<number>(1);
  const [statusNote, setStatusNote] = useState('');
  const [updatingStatus, setUpdatingStatus] = useState(false);
  const [statusError, setStatusError] = useState<string | null>(null);

  // Admin kargo bilgisi
  const [cargoCompanies, setCargoCompanies] = useState<CargoCompanyDto[]>([]);
  const [cargoCompanyId, setCargoCompanyId] = useState<number>(0);
  const [trackingNumber, setTrackingNumber] = useState('');
  const [shippedAtInput, setShippedAtInput] = useState('');
  const [shipDesc, setShipDesc] = useState('');
  const [markAsShipped, setMarkAsShipped] = useState(true);
  const [savingShipment, setSavingShipment] = useState(false);
  const [shipmentError, setShipmentError] = useState<string | null>(null);

  useEffect(() => {
    if (scope !== 'admin' || !orderId) return;
    let active = true;
    apiFetch<CargoCompanyDto[]>('/api/admin/cargo-companies?onlyActive=true')
      .then((list) => {
        if (!active) return;
        setCargoCompanies(list);
      })
      .catch(() => {
        // Kargo firmaları yüklenemezse form içinde kullanıcıya bildirilir
      });
    return () => {
      active = false;
    };
  }, [scope, orderId]);

  useEffect(() => {
    if (!orderId) {
      setDetail(null);
      return;
    }

    let active = true;
    setLoading(true);
    setError(null);
    setStatusError(null);
    setShipmentError(null);
    setStatusNote('');
    setCopiedTracking(false);

    const endpoint =
      scope === 'admin' ? `/api/admin/orders/${orderId}` : `/api/dealer/orders/${orderId}`;

    apiFetch<OrderDetailDto>(endpoint)
      .then((res) => {
        if (!active) return;
        setDetail(res);
        setNextStatus(res.statusCode);
        setCargoCompanyId(res.shipment?.cargoCompanyId ?? 0);
        setTrackingNumber(res.shipment?.trackingNumber ?? '');
        setShippedAtInput(toLocalDateTimeInput(res.shipment?.shippedAt));
        setShipDesc(res.shipment?.description ?? '');
        setMarkAsShipped(true);
      })
      .catch((err) => {
        if (!active) return;
        setError(err instanceof ApiError ? err.message : 'Sipariş detayı yüklenemedi.');
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [orderId, scope]);

  useEffect(() => {
    if (scope === 'admin' && cargoCompanyId === 0 && cargoCompanies.length > 0 && !detail?.shipment) {
      setCargoCompanyId(cargoCompanies[0].id);
    }
  }, [scope, cargoCompanyId, cargoCompanies, detail]);

  if (!orderId) return null;

  const syncFromDetail = (updated: OrderDetailDto) => {
    setDetail(updated);
    setNextStatus(updated.statusCode);
    setCargoCompanyId(updated.shipment?.cargoCompanyId ?? (cargoCompanies[0]?.id ?? 0));
    setTrackingNumber(updated.shipment?.trackingNumber ?? '');
    setShippedAtInput(toLocalDateTimeInput(updated.shipment?.shippedAt));
    setShipDesc(updated.shipment?.description ?? '');
    onUpdated?.(updated);
  };

  const handleStatusSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!detail) return;
    setUpdatingStatus(true);
    setStatusError(null);

    try {
      const updated = await apiFetch<OrderDetailDto>(`/api/admin/orders/${detail.id}/status`, {
        method: 'PATCH',
        body: JSON.stringify({
          newStatus: nextStatus,
          note: statusNote.trim() || undefined
        })
      });
      setStatusNote('');
      syncFromDetail(updated);
    } catch (err) {
      setStatusError(err instanceof ApiError ? err.message : 'Durum güncellenemedi.');
    } finally {
      setUpdatingStatus(false);
    }
  };

  const handleShipmentSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!detail) return;
    setSavingShipment(true);
    setShipmentError(null);

    try {
      const shippedIso = shippedAtInput ? new Date(shippedAtInput).toISOString() : undefined;
      const updated = await apiFetch<OrderDetailDto>(`/api/admin/orders/${detail.id}/shipment`, {
        method: 'PUT',
        body: JSON.stringify({
          cargoCompanyId,
          trackingNumber: trackingNumber.trim(),
          shippedAt: shippedIso,
          description: shipDesc.trim() || undefined,
          markOrderAsShipped: markAsShipped
        })
      });
      syncFromDetail(updated);
    } catch (err) {
      setShipmentError(err instanceof ApiError ? err.message : 'Kargo bilgisi kaydedilemedi.');
    } finally {
      setSavingShipment(false);
    }
  };

  const handleDeleteShipment = async () => {
    if (!detail?.shipment) return;
    setSavingShipment(true);
    setShipmentError(null);
    try {
      const updated = await apiFetch<OrderDetailDto>(`/api/admin/orders/${detail.id}/shipment`, {
        method: 'DELETE'
      });
      syncFromDetail(updated);
    } catch (err) {
      setShipmentError(err instanceof ApiError ? err.message : 'Kargo kaydı silinemedi.');
    } finally {
      setSavingShipment(false);
    }
  };

  const copyTrackingNumber = (value: string) => {
    void navigator.clipboard?.writeText(value);
    setCopiedTracking(true);
    window.setTimeout(() => setCopiedTracking(false), 2000);
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/55 p-4" onClick={onClose}>
      <div
        className="max-h-[92vh] w-full max-w-4xl overflow-y-auto border p-6 shadow-xl"
        onClick={(e) => e.stopPropagation()}
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div className="mb-4 flex items-start justify-between gap-3">
          <div>
            <p className="text-xs font-semibold" style={{ color: 'var(--text-secondary)' }}>
              Sipariş &amp; Kargo Detayı
            </p>
            <h2 className="text-lg font-bold sm:text-xl">
              {detail ? detail.orderNumber : 'Yükleniyor...'}
            </h2>
          </div>

          <button
            type="button"
            aria-label="Detayı kapat"
            onClick={onClose}
            className="cursor-pointer p-1 hover:opacity-75"
            style={{ color: 'var(--text-secondary)' }}
          >
            <X className="h-5 w-5" />
          </button>
        </div>

        {loading && (
          <div className="py-10 text-center text-sm" style={{ color: 'var(--text-secondary)' }}>
            Sipariş detayları yükleniyor...
          </div>
        )}

        {error && (
          <div className="flex items-center gap-2 border border-red-300 bg-red-50 px-4 py-3 text-sm text-red-700">
            <AlertCircle className="h-4 w-4 shrink-0" />
            <span>{error}</span>
          </div>
        )}

        {detail && (
          <div className="space-y-5">
            {/* Üst Bilgi & Kargo Kartları */}
            <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
              <div
                className="space-y-2 border p-4 text-xs"
                style={{
                  backgroundColor: 'var(--bg-page)',
                  borderColor: 'var(--border-color)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span style={{ color: 'var(--text-secondary)' }}>Sipariş Durumu</span>
                  <div className="flex items-center gap-1.5">
                    {detail.isOpen && (
                      <span
                        className="px-2 py-0.5 text-[10px] font-bold"
                        style={{
                          backgroundColor: 'var(--accent-soft)',
                          color: 'var(--accent-primary)',
                          borderRadius: 'var(--radius-btn)'
                        }}
                      >
                        Tamamlanmamış
                      </span>
                    )}
                    <span
                      className="px-2.5 py-0.5 text-xs font-semibold"
                      style={{
                        color: getOrderStatusTone(detail.statusCode).color,
                        backgroundColor: getOrderStatusTone(detail.statusCode).bg,
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      {detail.statusLabel}
                    </span>
                  </div>
                </div>
                <div className="flex justify-between">
                  <span style={{ color: 'var(--text-secondary)' }}>Sipariş Tarihi</span>
                  <span className="font-semibold">{formatDateTR(detail.createdAt)}</span>
                </div>
                <div className="flex justify-between">
                  <span style={{ color: 'var(--text-secondary)' }}>Genel Toplam</span>
                  <span className="text-sm font-extrabold" style={{ color: 'var(--accent-primary)' }}>
                    {formatCurrencyTRY(detail.totalAmount)}
                  </span>
                </div>
                {detail.dealerNote && (
                  <div className="border-t pt-2" style={{ borderColor: 'var(--border-color)' }}>
                    <span className="font-semibold">Bayi Notu:</span>{' '}
                    <span style={{ color: 'var(--text-secondary)' }}>{detail.dealerNote}</span>
                  </div>
                )}
              </div>

              <div
                className="space-y-2 border p-4 text-xs"
                style={{
                  backgroundColor: 'var(--bg-page)',
                  borderColor: 'var(--border-color)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                <div className="flex items-center gap-1.5 font-bold">
                  <Building2 className="h-4 w-4" style={{ color: 'var(--accent-primary)' }} />
                  <span>{detail.dealerCompanyName}</span>
                </div>
                <p style={{ color: 'var(--text-secondary)' }}>
                  Yetkili: {detail.dealerFullName} ({detail.dealerEmail})
                </p>
                {(detail.dealerPhone || detail.dealerCity) && (
                  <p style={{ color: 'var(--text-secondary)' }}>
                    {[detail.dealerPhone, detail.dealerCity].filter(Boolean).join(' • ')}
                  </p>
                )}

                {detail.shipment ? (
                  <div
                    className="mt-2 space-y-2 border-t pt-2.5"
                    style={{ borderColor: 'var(--border-color)' }}
                  >
                    <div className="flex items-center justify-between gap-2">
                      <span className="inline-flex items-center gap-1.5 font-bold">
                        <Truck className="h-3.5 w-3.5" style={{ color: 'var(--accent-primary)' }} />
                        {detail.shipment.cargoCompanyName}
                      </span>
                      <span style={{ color: 'var(--text-secondary)' }}>
                        {formatDateTR(detail.shipment.shippedAt)}
                      </span>
                    </div>

                    <div className="flex flex-wrap items-center justify-between gap-2">
                      <div className="flex items-center gap-1.5">
                        <span className="font-mono font-semibold">{detail.shipment.trackingNumber}</span>
                        <button
                          type="button"
                          onClick={() => copyTrackingNumber(detail.shipment!.trackingNumber)}
                          className="inline-flex cursor-pointer items-center gap-1 border px-1.5 py-0.5 text-[11px]"
                          style={{
                            backgroundColor: 'var(--bg-surface)',
                            borderColor: 'var(--border-color)',
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          {copiedTracking ? <Check className="h-3 w-3 text-green-600" /> : <Copy className="h-3 w-3" />}
                          {copiedTracking ? 'Kopyalandı' : 'Kopyala'}
                        </button>
                      </div>

                      <a
                        href={detail.shipment.trackingUrl}
                        target="_blank"
                        rel="noopener noreferrer"
                        className="inline-flex items-center gap-1 px-2.5 py-1 font-semibold transition hover:opacity-90"
                        style={{
                          backgroundColor: 'var(--accent-primary)',
                          color: 'var(--accent-text)',
                          borderRadius: 'var(--radius-btn)'
                        }}
                      >
                        Kargo Sayfasında Takip Et
                        <ExternalLink className="h-3 w-3" />
                      </a>
                    </div>

                    {detail.shipment.description && (
                      <p style={{ color: 'var(--text-secondary)' }}>
                        Açıklama: {detail.shipment.description}
                      </p>
                    )}
                  </div>
                ) : (
                  <p
                    className="mt-2 border-t pt-2 text-[11px]"
                    style={{ borderColor: 'var(--border-color)', color: 'var(--text-secondary)' }}
                  >
                    Bu sipariş için henüz kargo bilgisi tanımlanmamıştır.
                  </p>
                )}
              </div>
            </div>

            {/* Admin Kargo Bilgisi & Sipariş Durum Yönetimi */}
            {scope === 'admin' && (
              <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
                <form
                  onSubmit={handleStatusSubmit}
                  className="space-y-3 border p-4"
                  style={{
                    backgroundColor: 'var(--bg-muted)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  <p className="text-xs font-bold">Sipariş Durumunu Güncelle</p>

                  {statusError && (
                    <div className="border border-red-300 bg-red-50 px-3 py-2 text-xs text-red-700">
                      {statusError}
                    </div>
                  )}

                  <div className="space-y-2.5">
                    <select
                      aria-label="Yeni sipariş durumu"
                      value={nextStatus}
                      onChange={(e) => setNextStatus(Number(e.target.value))}
                      className="w-full border px-3 py-2 text-xs font-semibold outline-none"
                      style={{
                        backgroundColor: 'var(--bg-surface)',
                        borderColor: 'var(--border-color)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      {ORDER_STATUS_OPTIONS.map((opt) => (
                        <option key={opt.code} value={opt.code}>
                          {opt.label}
                        </option>
                      ))}
                    </select>

                    <input
                      type="text"
                      maxLength={400}
                      value={statusNote}
                      onChange={(e) => setStatusNote(e.target.value)}
                      placeholder="Durum değişikliği notu (opsiyonel)..."
                      className="w-full border px-3 py-2 text-xs outline-none"
                      style={{
                        backgroundColor: 'var(--bg-surface)',
                        borderColor: 'var(--border-color)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    />

                    <button
                      type="submit"
                      disabled={updatingStatus || nextStatus === detail.statusCode}
                      className="w-full cursor-pointer px-4 py-2 text-xs font-semibold disabled:cursor-not-allowed disabled:opacity-50"
                      style={{
                        backgroundColor: 'var(--accent-primary)',
                        color: 'var(--accent-text)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      {updatingStatus ? 'Kaydediliyor...' : 'Durumu Güncelle'}
                    </button>
                  </div>
                </form>

                <form
                  onSubmit={handleShipmentSubmit}
                  className="space-y-3 border p-4"
                  style={{
                    backgroundColor: 'var(--bg-muted)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  <div className="flex items-center justify-between">
                    <p className="text-xs font-bold">
                      {detail.shipment ? 'Kargo Bilgisini Güncelle' : 'Kargo Bilgisi Tanımla'}
                    </p>
                    {detail.shipment && (
                      <button
                        type="button"
                        disabled={savingShipment}
                        onClick={() => void handleDeleteShipment()}
                        className="inline-flex cursor-pointer items-center gap-1 text-[11px] font-semibold text-red-600 hover:underline"
                      >
                        <Trash2 className="h-3 w-3" />
                        Kargoyu Sil
                      </button>
                    )}
                  </div>

                  {shipmentError && (
                    <div className="border border-red-300 bg-red-50 px-3 py-2 text-xs text-red-700">
                      {shipmentError}
                    </div>
                  )}

                  <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
                    <select
                      aria-label="Kargo firması"
                      required
                      value={cargoCompanyId}
                      onChange={(e) => setCargoCompanyId(Number(e.target.value))}
                      className="border px-3 py-2 text-xs font-semibold outline-none"
                      style={{
                        backgroundColor: 'var(--bg-surface)',
                        borderColor: 'var(--border-color)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      {cargoCompanies.map((c) => (
                        <option key={c.id} value={c.id}>
                          {c.name}
                        </option>
                      ))}
                    </select>

                    <input
                      type="text"
                      required
                      minLength={3}
                      maxLength={80}
                      value={trackingNumber}
                      onChange={(e) => setTrackingNumber(e.target.value)}
                      placeholder="Takip numarası *"
                      className="border px-3 py-2 text-xs outline-none"
                      style={{
                        backgroundColor: 'var(--bg-surface)',
                        borderColor: 'var(--border-color)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    />
                  </div>

                  <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
                    <input
                      type="datetime-local"
                      aria-label="Kargoya verilme tarihi"
                      value={shippedAtInput}
                      onChange={(e) => setShippedAtInput(e.target.value)}
                      className="border px-3 py-2 text-xs outline-none"
                      style={{
                        backgroundColor: 'var(--bg-surface)',
                        borderColor: 'var(--border-color)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    />

                    <input
                      type="text"
                      maxLength={400}
                      value={shipDesc}
                      onChange={(e) => setShipDesc(e.target.value)}
                      placeholder="Kargo açıklaması (opsiyonel)"
                      className="border px-3 py-2 text-xs outline-none"
                      style={{
                        backgroundColor: 'var(--bg-surface)',
                        borderColor: 'var(--border-color)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    />
                  </div>

                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <label className="inline-flex cursor-pointer items-center gap-1.5 text-[11px] font-semibold">
                      <input
                        type="checkbox"
                        checked={markAsShipped}
                        onChange={(e) => setMarkAsShipped(e.target.checked)}
                      />
                      <span>Durumu &quot;Kargoya Verildi&quot; yap</span>
                    </label>

                    <button
                      type="submit"
                      disabled={savingShipment || detail.statusCode === 7 || cargoCompanyId <= 0}
                      className="cursor-pointer px-4 py-2 text-xs font-semibold disabled:cursor-not-allowed disabled:opacity-50"
                      style={{
                        backgroundColor: 'var(--accent-primary)',
                        color: 'var(--accent-text)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      {savingShipment ? 'Kaydediliyor...' : 'Kargo Bilgisini Kaydet'}
                    </button>
                  </div>
                </form>
              </div>
            )}

            {/* Sipariş Kalemleri */}
            <div
              className="overflow-hidden border"
              style={{ borderColor: 'var(--border-color)', borderRadius: 'var(--radius-btn)' }}
            >
              <div className="overflow-x-auto">
                <table className="w-full min-w-[540px] text-left text-xs">
                  <thead>
                    <tr
                      className="border-b font-semibold"
                      style={{
                        backgroundColor: 'var(--bg-muted)',
                        borderColor: 'var(--border-color)',
                        color: 'var(--text-secondary)'
                      }}
                    >
                      <th className="px-4 py-2.5">Kod</th>
                      <th className="px-4 py-2.5">Ürün Adı (Sipariş Anı)</th>
                      <th className="px-4 py-2.5 text-right">Birim Fiyat</th>
                      <th className="px-4 py-2.5 text-center">Adet</th>
                      <th className="px-4 py-2.5 text-right">Satır Toplamı</th>
                    </tr>
                  </thead>
                  <tbody>
                    {detail.items.map((item) => (
                      <tr
                        key={item.id}
                        className="border-b last:border-b-0"
                        style={{ borderColor: 'var(--border-color)' }}
                      >
                        <td className="px-4 py-2.5 font-mono font-semibold" style={{ color: 'var(--accent-primary)' }}>
                          {item.productCode}
                        </td>
                        <td className="px-4 py-2.5 font-medium">{item.productName}</td>
                        <td className="px-4 py-2.5 text-right">{formatCurrencyTRY(item.unitPrice)}</td>
                        <td className="px-4 py-2.5 text-center font-semibold">{item.quantity}</td>
                        <td className="px-4 py-2.5 text-right font-bold">
                          {formatCurrencyTRY(item.lineTotal)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                  <tfoot>
                    <tr style={{ backgroundColor: 'var(--bg-muted)' }}>
                      <td colSpan={4} className="px-4 py-2.5 text-right font-bold">
                        Genel Sipariş Toplamı
                      </td>
                      <td className="px-4 py-2.5 text-right text-sm font-extrabold" style={{ color: 'var(--accent-primary)' }}>
                        {formatCurrencyTRY(detail.totalAmount)}
                      </td>
                    </tr>
                  </tfoot>
                </table>
              </div>
            </div>

            {/* Durum Tarihçesi */}
            <div>
              <h3 className="mb-2 flex items-center gap-1.5 text-xs font-bold">
                <Clock className="h-3.5 w-3.5" style={{ color: 'var(--accent-primary)' }} />
                Sipariş Durum Tarihçesi
              </h3>
              <ul className="space-y-2">
                {detail.statusHistory.map((hist) => (
                  <li
                    key={hist.id}
                    className="flex flex-wrap items-center justify-between gap-2 border px-3 py-2 text-xs"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  >
                    <div>
                      <span className="font-semibold">
                        {hist.oldStatusLabel ? `${hist.oldStatusLabel} → ` : ''}
                        {hist.newStatusLabel}
                      </span>
                      <span className="ml-2" style={{ color: 'var(--text-secondary)' }}>
                        ({hist.changedByName})
                      </span>
                      {hist.note && (
                        <p className="mt-0.5 text-[11px]" style={{ color: 'var(--text-secondary)' }}>
                          {hist.note}
                        </p>
                      )}
                    </div>
                    <span className="text-[11px]" style={{ color: 'var(--text-secondary)' }}>
                      {formatDateTR(hist.changedAt)}
                    </span>
                  </li>
                ))}
              </ul>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
