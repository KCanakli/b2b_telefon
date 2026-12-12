import { useCallback, useEffect, useState, type FormEvent } from 'react';
import {
  AlertCircle,
  Building2,
  ChevronLeft,
  ChevronRight,
  Edit3,
  ExternalLink,
  Plus,
  Power,
  Search,
  Truck,
  X
} from 'lucide-react';
import { OrderDetailModal } from '../../components/orders/OrderDetailModal';
import { apiFetch, ApiError } from '../../services/apiClient';
import type { PagedResult } from '../../types/catalog';
import type { OrderListItemDto } from '../../types/orders';
import type { AdminShipmentListItemDto, CargoCompanyDto } from '../../types/shipments';
import { formatCurrencyTRY, formatDateTR, getOrderStatusTone } from '../../utils/formatters';

type ActiveTab = 'shipments' | 'companies';

export function AdminShipmentsPage() {
  const [tab, setTab] = useState<ActiveTab>('shipments');

  // Sevkiyat listesi
  const [shipmentsPage, setShipmentsPage] = useState<PagedResult<AdminShipmentListItemDto> | null>(null);
  const [cargoCompanies, setCargoCompanies] = useState<CargoCompanyDto[]>([]);
  const [companyFilter, setCompanyFilter] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState<20 | 50 | 100>(20);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Sipariş detay/kargo düzenleme modalı
  const [selectedOrderId, setSelectedOrderId] = useState<string | null>(null);

  // Açık sipariş seçip hızlı kargo girme modalı
  const [pickerOpen, setPickerOpen] = useState(false);
  const [openOrders, setOpenOrders] = useState<OrderListItemDto[]>([]);

  // Kargo firması modalı
  const [companyModalOpen, setCompanyModalOpen] = useState(false);
  const [editingCompany, setEditingCompany] = useState<CargoCompanyDto | null>(null);
  const [compName, setCompName] = useState('');
  const [compCode, setCompCode] = useState('');
  const [compTemplate, setCompTemplate] = useState('');
  const [compActive, setCompActive] = useState(true);
  const [compError, setCompError] = useState<string | null>(null);
  const [savingCompany, setSavingCompany] = useState(false);

  const loadCompanies = useCallback(async () => {
    const data = await apiFetch<CargoCompanyDto[]>('/api/admin/cargo-companies');
    setCargoCompanies(data);
  }, []);

  const loadShipments = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const params = new URLSearchParams();
      params.set('page', String(page));
      params.set('pageSize', String(pageSize));
      if (companyFilter) params.set('cargoCompanyId', companyFilter);
      if (search.trim()) params.set('search', search.trim());

      const data = await apiFetch<PagedResult<AdminShipmentListItemDto>>(
        `/api/admin/shipments?${params.toString()}`
      );
      setShipmentsPage(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Sevkiyatlar yüklenemedi.');
    } finally {
      setLoading(false);
    }
  }, [page, pageSize, companyFilter, search]);

  useEffect(() => {
    void loadCompanies();
  }, [loadCompanies]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void loadShipments();
    }, 200);
    return () => window.clearTimeout(timer);
  }, [loadShipments]);

  const openOrderPicker = async () => {
    setPickerOpen(true);
    try {
      const res = await apiFetch<PagedResult<OrderListItemDto>>('/api/admin/orders?onlyOpen=true&pageSize=50');
      setOpenOrders(res.items);
    } catch {
      setOpenOrders([]);
    }
  };

  const openCompanyModal = (company?: CargoCompanyDto) => {
    setEditingCompany(company ?? null);
    setCompName(company?.name ?? '');
    setCompCode(company?.providerCode ?? '');
    setCompTemplate(company?.trackingUrlTemplate ?? 'https://kargo.example.com/takip?no={trackingNumber}');
    setCompActive(company?.isActive ?? true);
    setCompError(null);
    setCompanyModalOpen(true);
  };

  const handleSaveCompany = async (e: FormEvent) => {
    e.preventDefault();
    setSavingCompany(true);
    setCompError(null);
    try {
      const payload = {
        name: compName.trim(),
        providerCode: compCode.trim(),
        trackingUrlTemplate: compTemplate.trim(),
        isActive: compActive
      };
      if (editingCompany) {
        await apiFetch<CargoCompanyDto>(`/api/admin/cargo-companies/${editingCompany.id}`, {
          method: 'PUT',
          body: JSON.stringify(payload)
        });
      } else {
        await apiFetch<CargoCompanyDto>('/api/admin/cargo-companies', {
          method: 'POST',
          body: JSON.stringify(payload)
        });
      }
      setCompanyModalOpen(false);
      await loadCompanies();
    } catch (err) {
      setCompError(err instanceof ApiError ? err.message : 'Kargo firması kaydedilemedi.');
    } finally {
      setSavingCompany(false);
    }
  };

  const toggleCompanyStatus = async (c: CargoCompanyDto) => {
    const updated = await apiFetch<CargoCompanyDto>(`/api/admin/cargo-companies/${c.id}/status`, {
      method: 'PATCH',
      body: JSON.stringify({ isActive: !c.isActive })
    });
    setCargoCompanies((prev) => prev.map((x) => (x.id === c.id ? updated : x)));
  };

  const items = shipmentsPage?.items ?? [];

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-lg font-bold sm:text-xl">Kargo Takip Sistemi &amp; Sevkiyatlar</h2>
          <p className="text-xs sm:text-sm" style={{ color: 'var(--text-secondary)' }}>
            Siparişlere kargo takip numarası tanımlayın ve kargo firmalarının takip şablonlarını yönetin.
          </p>
        </div>

        <button
          type="button"
          onClick={() => (tab === 'shipments' ? void openOrderPicker() : openCompanyModal())}
          className="inline-flex cursor-pointer items-center gap-2 px-4 py-2 text-xs font-semibold shadow-xs transition hover:opacity-90"
          style={{
            backgroundColor: 'var(--accent-primary)',
            color: 'var(--accent-text)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <Plus className="h-4 w-4" />
          {tab === 'shipments' ? 'Siparişe Kargo Gir' : 'Yeni Kargo Firması'}
        </button>
      </div>

      {/* Sekmeler */}
      <div className="flex gap-2">
        <button
          type="button"
          onClick={() => setTab('shipments')}
          className="inline-flex cursor-pointer items-center gap-2 border px-4 py-2 text-xs font-semibold"
          style={{
            backgroundColor: tab === 'shipments' ? 'var(--accent-soft)' : 'var(--bg-surface)',
            borderColor: tab === 'shipments' ? 'var(--accent-primary)' : 'var(--border-color)',
            color: tab === 'shipments' ? 'var(--accent-primary)' : 'var(--text-secondary)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <Truck className="h-4 w-4" />
          Sevkiyatlar ({shipmentsPage?.totalCount ?? 0})
        </button>

        <button
          type="button"
          onClick={() => setTab('companies')}
          className="inline-flex cursor-pointer items-center gap-2 border px-4 py-2 text-xs font-semibold"
          style={{
            backgroundColor: tab === 'companies' ? 'var(--accent-soft)' : 'var(--bg-surface)',
            borderColor: tab === 'companies' ? 'var(--accent-primary)' : 'var(--border-color)',
            color: tab === 'companies' ? 'var(--accent-primary)' : 'var(--text-secondary)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <Building2 className="h-4 w-4" />
          Kargo Firmaları ({cargoCompanies.length})
        </button>
      </div>

      {error && (
        <div className="flex items-center gap-2 border border-red-300 bg-red-50 px-4 py-3 text-sm text-red-700">
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {tab === 'shipments' ? (
        <>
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
                placeholder="Sipariş no, takip numarası veya bayi ara..."
                className="w-full border py-2 pr-3 pl-9 text-sm outline-none"
                style={{
                  backgroundColor: 'var(--bg-page)',
                  borderColor: 'var(--border-color)',
                  borderRadius: 'var(--radius-btn)'
                }}
              />
            </div>

            <select
              aria-label="Kargo firması filtresi"
              value={companyFilter}
              onChange={(e) => {
                setCompanyFilter(e.target.value);
                setPage(1);
              }}
              className="border px-3 py-2 text-xs font-semibold outline-none"
              style={{
                backgroundColor: 'var(--bg-page)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              <option value="">Tüm Kargo Firmaları</option>
              {cargoCompanies.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name}
                </option>
              ))}
            </select>

            <select
              aria-label="Sayfa başına sevkiyat"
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

          <div
            className="overflow-hidden border shadow-xs"
            style={{
              backgroundColor: 'var(--bg-surface)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-card)'
            }}
          >
            <div className="overflow-x-auto">
              <table className="w-full min-w-[880px] text-left text-sm">
                <thead>
                  <tr
                    className="border-b text-xs font-semibold"
                    style={{
                      backgroundColor: 'var(--bg-muted)',
                      borderColor: 'var(--border-color)',
                      color: 'var(--text-secondary)'
                    }}
                  >
                    <th className="px-5 py-3">Sipariş &amp; Bayi</th>
                    <th className="px-4 py-3">Kargo Firması</th>
                    <th className="px-4 py-3">Takip No</th>
                    <th className="px-4 py-3">Sevk Tarihi</th>
                    <th className="px-4 py-3">Sipariş Durumu</th>
                    <th className="px-4 py-3 text-right">Tutar</th>
                    <th className="px-5 py-3 text-right">İşlem</th>
                  </tr>
                </thead>
                <tbody>
                  {loading && items.length === 0 ? (
                    <tr>
                      <td colSpan={7} className="px-5 py-8 text-center" style={{ color: 'var(--text-secondary)' }}>
                        Sevkiyatlar yükleniyor...
                      </td>
                    </tr>
                  ) : items.length === 0 ? (
                    <tr>
                      <td colSpan={7} className="px-5 py-8 text-center" style={{ color: 'var(--text-secondary)' }}>
                        Kargo kaydı bulunamadı.
                      </td>
                    </tr>
                  ) : (
                    items.map((row) => {
                      const tone = getOrderStatusTone(row.orderStatusCode);
                      return (
                        <tr
                          key={row.shipmentId}
                          className="border-b last:border-b-0"
                          style={{ borderColor: 'var(--border-color)' }}
                        >
                          <td className="px-5 py-3.5">
                            <p className="font-semibold">{row.orderNumber}</p>
                            <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
                              {row.dealerCompanyName}
                            </p>
                          </td>
                          <td className="px-4 py-3.5 font-medium">{row.cargoCompanyName}</td>
                          <td className="px-4 py-3.5 text-xs">
                            <div className="flex items-center gap-2">
                              <span className="font-mono font-semibold">{row.trackingNumber}</span>
                              {row.trackingUrl && (
                                <a
                                  href={row.trackingUrl}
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
                          </td>
                          <td className="px-4 py-3.5 text-xs" style={{ color: 'var(--text-secondary)' }}>
                            {formatDateTR(row.shippedAt)}
                          </td>
                          <td className="px-4 py-3.5">
                            <span
                              className="inline-flex px-2.5 py-0.5 text-xs font-semibold"
                              style={{
                                color: tone.color,
                                backgroundColor: tone.bg,
                                borderRadius: 'var(--radius-btn)'
                              }}
                            >
                              {row.orderStatusLabel}
                            </span>
                          </td>
                          <td className="px-4 py-3.5 text-right font-bold">
                            {formatCurrencyTRY(row.orderTotalAmount)}
                          </td>
                          <td className="px-5 py-3.5 text-right">
                            <button
                              type="button"
                              onClick={() => setSelectedOrderId(row.orderId)}
                              className="inline-flex cursor-pointer items-center gap-1 border px-3 py-1.5 text-xs font-semibold"
                              style={{
                                backgroundColor: 'var(--bg-muted)',
                                borderColor: 'var(--border-color)',
                                borderRadius: 'var(--radius-btn)'
                              }}
                            >
                              <Edit3 className="h-3.5 w-3.5" />
                              Düzenle
                            </button>
                          </td>
                        </tr>
                      );
                    })
                  )}
                </tbody>
              </table>
            </div>

            {shipmentsPage && (
              <div
                className="flex flex-wrap items-center justify-between gap-3 border-t px-5 py-3 text-xs"
                style={{ borderColor: 'var(--border-color)', color: 'var(--text-secondary)' }}
              >
                <span>
                  Toplam <strong>{shipmentsPage.totalCount}</strong> sevkiyat • Sayfa{' '}
                  <strong>{shipmentsPage.page}</strong> / <strong>{Math.max(1, shipmentsPage.totalPages)}</strong>
                </span>
                <div className="flex items-center gap-1.5">
                  <button
                    type="button"
                    disabled={shipmentsPage.page <= 1}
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
                    disabled={shipmentsPage.page >= shipmentsPage.totalPages}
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
        </>
      ) : (
        <div
          className="overflow-hidden border shadow-xs"
          style={{
            backgroundColor: 'var(--bg-surface)',
            borderColor: 'var(--border-color)',
            borderRadius: 'var(--radius-card)'
          }}
        >
          <div className="overflow-x-auto">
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
                  <th className="px-5 py-3">Firma Adı</th>
                  <th className="px-4 py-3">Sağlayıcı Kodu</th>
                  <th className="px-4 py-3">Takip URL Şablonu</th>
                  <th className="px-4 py-3 text-center">Gönderi</th>
                  <th className="px-4 py-3">Durum</th>
                  <th className="px-5 py-3 text-right">İşlem</th>
                </tr>
              </thead>
              <tbody>
                {cargoCompanies.map((c) => (
                  <tr key={c.id} className="border-b last:border-b-0" style={{ borderColor: 'var(--border-color)' }}>
                    <td className="px-5 py-3 font-semibold">{c.name}</td>
                    <td className="px-4 py-3 font-mono text-xs">{c.providerCode}</td>
                    <td className="max-w-xs truncate px-4 py-3 text-xs" style={{ color: 'var(--text-secondary)' }}>
                      {c.trackingUrlTemplate}
                    </td>
                    <td className="px-4 py-3 text-center font-semibold">{c.shipmentCount}</td>
                    <td className="px-4 py-3">
                      <span
                        className="inline-flex px-2.5 py-0.5 text-xs font-semibold"
                        style={{
                          backgroundColor: c.isActive ? 'rgba(22, 163, 74, 0.14)' : 'rgba(220, 38, 38, 0.14)',
                          color: c.isActive ? '#16a34a' : '#dc2626',
                          borderRadius: 'var(--radius-btn)'
                        }}
                      >
                        {c.isActive ? 'Aktif' : 'Pasif'}
                      </span>
                    </td>
                    <td className="px-5 py-3 text-right">
                      <div className="inline-flex gap-1.5">
                        <button
                          type="button"
                          onClick={() => openCompanyModal(c)}
                          className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 text-xs font-semibold"
                          style={{
                            backgroundColor: 'var(--bg-muted)',
                            borderColor: 'var(--border-color)',
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          <Edit3 className="h-3.5 w-3.5" />
                          Düzenle
                        </button>
                        <button
                          type="button"
                          onClick={() => void toggleCompanyStatus(c)}
                          className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 text-xs font-semibold"
                          style={{
                            backgroundColor: 'var(--bg-muted)',
                            borderColor: 'var(--border-color)',
                            color: c.isActive ? '#dc2626' : '#16a34a',
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          <Power className="h-3.5 w-3.5" />
                          {c.isActive ? 'Pasife Al' : 'Aktifleştir'}
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Açık Sipariş Seçme Modalı */}
      {pickerOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4">
          <div
            className="max-h-[85vh] w-full max-w-lg overflow-y-auto border p-6 shadow-xl"
            style={{
              backgroundColor: 'var(--bg-surface)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-card)'
            }}
          >
            <div className="mb-4 flex items-center justify-between">
              <h3 className="text-base font-bold">Kargo Girilecek Siparişi Seçin</h3>
              <button type="button" onClick={() => setPickerOpen(false)}>
                <X className="h-5 w-5" />
              </button>
            </div>
            <div className="space-y-2">
              {openOrders.length === 0 ? (
                <p className="text-sm" style={{ color: 'var(--text-secondary)' }}>
                  Açık sipariş bulunmuyor.
                </p>
              ) : (
                openOrders.map((ord) => (
                  <button
                    key={ord.id}
                    type="button"
                    onClick={() => {
                      setPickerOpen(false);
                      setSelectedOrderId(ord.id);
                    }}
                    className="flex w-full cursor-pointer items-center justify-between border p-3 text-left text-xs transition hover:opacity-85"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  >
                    <div>
                      <p className="font-bold">{ord.orderNumber}</p>
                      <p style={{ color: 'var(--text-secondary)' }}>
                        {ord.dealerCompanyName} • {ord.statusLabel}
                      </p>
                    </div>
                    <span className="font-bold" style={{ color: 'var(--accent-primary)' }}>
                      {formatCurrencyTRY(ord.totalAmount)}
                    </span>
                  </button>
                ))
              )}
            </div>
          </div>
        </div>
      )}

      {/* Kargo Firması Modalı */}
      {companyModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4">
          <div
            className="w-full max-w-md border p-6 shadow-xl"
            style={{
              backgroundColor: 'var(--bg-surface)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-card)'
            }}
          >
            <div className="mb-4 flex items-center justify-between">
              <h3 className="text-base font-bold">
                {editingCompany ? 'Kargo Firmasını Düzenle' : 'Yeni Kargo Firması'}
              </h3>
              <button type="button" onClick={() => setCompanyModalOpen(false)}>
                <X className="h-5 w-5" />
              </button>
            </div>

            {compError && (
              <div className="mb-3 border border-red-300 bg-red-50 px-3 py-2 text-xs text-red-700">
                {compError}
              </div>
            )}

            <form onSubmit={handleSaveCompany} className="space-y-3 text-sm">
              <div>
                <label className="mb-1 block text-xs font-semibold">Firma Adı *</label>
                <input
                  type="text"
                  required
                  maxLength={80}
                  value={compName}
                  onChange={(e) => setCompName(e.target.value)}
                  className="w-full border px-3 py-2 outline-none"
                  style={{
                    backgroundColor: 'var(--bg-page)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                />
              </div>

              <div>
                <label className="mb-1 block text-xs font-semibold">Sağlayıcı Kodu *</label>
                <input
                  type="text"
                  required
                  maxLength={40}
                  value={compCode}
                  onChange={(e) => setCompCode(e.target.value)}
                  className="w-full border px-3 py-2 uppercase outline-none"
                  style={{
                    backgroundColor: 'var(--bg-page)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                />
              </div>

              <div>
                <label className="mb-1 block text-xs font-semibold">
                  Takip URL Şablonu (https:// ... {'{trackingNumber}'}) *
                </label>
                <input
                  type="url"
                  required
                  maxLength={320}
                  value={compTemplate}
                  onChange={(e) => setCompTemplate(e.target.value)}
                  className="w-full border px-3 py-2 text-xs outline-none"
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
                  checked={compActive}
                  onChange={(e) => setCompActive(e.target.checked)}
                />
                <span>Aktif</span>
              </label>

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setCompanyModalOpen(false)}
                  className="cursor-pointer border px-4 py-2 text-xs font-semibold"
                  style={{
                    backgroundColor: 'var(--bg-muted)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  İptal
                </button>
                <button
                  type="submit"
                  disabled={savingCompany}
                  className="cursor-pointer px-4 py-2 text-xs font-semibold"
                  style={{
                    backgroundColor: 'var(--accent-primary)',
                    color: 'var(--accent-text)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  {savingCompany ? 'Kaydediliyor...' : 'Kaydet'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      <OrderDetailModal
        orderId={selectedOrderId}
        scope="admin"
        onClose={() => setSelectedOrderId(null)}
        onUpdated={() => {
          void loadShipments();
          void loadCompanies();
        }}
      />
    </div>
  );
}
