import { useCallback, useEffect, useState, type FormEvent } from 'react';
import {
  AlertCircle,
  Building2,
  Edit3,
  Plus,
  Power,
  Search,
  X
} from 'lucide-react';
import { apiFetch, ApiError } from '../../services/apiClient';
import type { AdminDealerDto, CreateDealerPayload, UpdateDealerPayload } from '../../types/admin';
import { formatCurrencyTRY, formatDateTR } from '../../utils/formatters';

type StatusFilter = 'all' | 'active' | 'inactive';

interface DealerFormState {
  email: string;
  password: string;
  fullName: string;
  companyName: string;
  taxNumber: string;
  taxOffice: string;
  phone: string;
  city: string;
  address: string;
}

const EMPTY_FORM: DealerFormState = {
  email: '',
  password: '',
  fullName: '',
  companyName: '',
  taxNumber: '',
  taxOffice: '',
  phone: '',
  city: '',
  address: ''
};

export function AdminDealersPage() {
  const [dealers, setDealers] = useState<AdminDealerDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<StatusFilter>('all');

  const [modalOpen, setModalOpen] = useState(false);
  const [editingDealer, setEditingDealer] = useState<AdminDealerDto | null>(null);
  const [form, setForm] = useState<DealerFormState>(EMPTY_FORM);
  const [formError, setFormError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [busyDealerId, setBusyDealerId] = useState<string | null>(null);

  const loadDealers = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const params = new URLSearchParams();
      if (search.trim()) params.set('search', search.trim());
      if (statusFilter === 'active') params.set('isActive', 'true');
      if (statusFilter === 'inactive') params.set('isActive', 'false');

      const query = params.toString();
      const url = query ? `/api/admin/dealers?${query}` : '/api/admin/dealers';
      const data = await apiFetch<AdminDealerDto[]>(url);
      setDealers(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Bayi listesi alınamadı.');
    } finally {
      setLoading(false);
    }
  }, [search, statusFilter]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void loadDealers();
    }, 200);
    return () => window.clearTimeout(timer);
  }, [loadDealers]);

  const openCreateModal = () => {
    setEditingDealer(null);
    setForm(EMPTY_FORM);
    setFormError(null);
    setModalOpen(true);
  };

  const openEditModal = (dealer: AdminDealerDto) => {
    setEditingDealer(dealer);
    setForm({
      email: dealer.email,
      password: '',
      fullName: dealer.fullName,
      companyName: dealer.companyName,
      taxNumber: dealer.taxNumber ?? '',
      taxOffice: dealer.taxOffice ?? '',
      phone: dealer.phone ?? '',
      city: dealer.city ?? '',
      address: dealer.address ?? ''
    });
    setFormError(null);
    setModalOpen(true);
  };

  const handleSave = async (e: FormEvent) => {
    e.preventDefault();
    setFormError(null);
    setSaving(true);

    try {
      if (editingDealer) {
        const payload: UpdateDealerPayload = {
          fullName: form.fullName.trim(),
          companyName: form.companyName.trim(),
          taxNumber: form.taxNumber.trim() || undefined,
          taxOffice: form.taxOffice.trim() || undefined,
          phone: form.phone.trim() || undefined,
          city: form.city.trim() || undefined,
          address: form.address.trim() || undefined
        };
        await apiFetch<AdminDealerDto>(`/api/admin/dealers/${editingDealer.id}`, {
          method: 'PUT',
          body: JSON.stringify(payload)
        });
      } else {
        const payload: CreateDealerPayload = {
          email: form.email.trim(),
          password: form.password,
          fullName: form.fullName.trim(),
          companyName: form.companyName.trim(),
          taxNumber: form.taxNumber.trim() || undefined,
          taxOffice: form.taxOffice.trim() || undefined,
          phone: form.phone.trim() || undefined,
          city: form.city.trim() || undefined,
          address: form.address.trim() || undefined
        };
        await apiFetch<AdminDealerDto>('/api/admin/dealers', {
          method: 'POST',
          body: JSON.stringify(payload)
        });
      }

      setModalOpen(false);
      await loadDealers();
    } catch (err) {
      setFormError(err instanceof ApiError ? err.message : 'Kayıt sırasında hata oluştu.');
    } finally {
      setSaving(false);
    }
  };

  const toggleDealerStatus = async (dealer: AdminDealerDto) => {
    setBusyDealerId(dealer.id);
    setError(null);
    try {
      const updated = await apiFetch<AdminDealerDto>(`/api/admin/dealers/${dealer.id}/status`, {
        method: 'PATCH',
        body: JSON.stringify({ isActive: !dealer.isActive })
      });
      setDealers((prev) => prev.map((d) => (d.id === dealer.id ? updated : d)));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Bayi durumu güncellenemedi.');
    } finally {
      setBusyDealerId(null);
    }
  };

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-lg font-bold sm:text-xl">Bayi Hesapları</h2>
          <p className="text-xs sm:text-sm" style={{ color: 'var(--text-secondary)' }}>
            Yeni bayi tanımlama, iletişim/vergi bilgisi güncelleme ve oturum erişimi yönetimi.
          </p>
        </div>

        <button
          type="button"
          onClick={openCreateModal}
          className="inline-flex cursor-pointer items-center gap-2 px-4 py-2 text-xs font-semibold shadow-xs transition hover:opacity-90"
          style={{
            backgroundColor: 'var(--accent-primary)',
            color: 'var(--accent-text)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <Plus className="h-4 w-4" />
          Yeni Bayi Ekle
        </button>
      </div>

      {/* Arama ve Durum Filtresi */}
      <div
        className="flex flex-col gap-3 border p-4 sm:flex-row sm:items-center sm:justify-between"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div className="relative flex-1">
          <Search
            className="pointer-events-none absolute top-1/2 left-3 h-4 w-4 -translate-y-1/2"
            style={{ color: 'var(--text-secondary)' }}
          />
          <input
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Firma adı, yetkili, e-posta, şehir veya vergi no ile ara..."
            className="w-full border py-2 pr-3 pl-9 text-sm outline-none"
            style={{
              backgroundColor: 'var(--bg-page)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-btn)',
              color: 'var(--text-primary)'
            }}
          />
        </div>

        <div className="flex items-center gap-1.5">
          {(
            [
              { key: 'all', label: 'Tümü' },
              { key: 'active', label: 'Aktif' },
              { key: 'inactive', label: 'Pasif' }
            ] as const
          ).map((opt) => {
            const active = statusFilter === opt.key;
            return (
              <button
                key={opt.key}
                type="button"
                onClick={() => setStatusFilter(opt.key)}
                className="cursor-pointer border px-3 py-1.5 text-xs font-semibold transition"
                style={{
                  backgroundColor: active ? 'var(--accent-soft)' : 'var(--bg-muted)',
                  borderColor: active ? 'var(--accent-primary)' : 'var(--border-color)',
                  color: active ? 'var(--accent-primary)' : 'var(--text-secondary)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                {opt.label}
              </button>
            );
          })}
        </div>
      </div>

      {error && (
        <div
          className="flex items-center gap-2 border border-red-300 bg-red-50 px-4 py-3 text-sm text-red-700"
          style={{ borderRadius: 'var(--radius-btn)' }}
        >
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {/* Bayi Listesi Tablosu */}
      <div
        className="overflow-hidden border shadow-xs"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div className="overflow-x-auto">
          <table className="w-full min-w-[820px] text-left text-sm">
            <thead>
              <tr
                className="border-b text-xs font-semibold"
                style={{
                  backgroundColor: 'var(--bg-muted)',
                  borderColor: 'var(--border-color)',
                  color: 'var(--text-secondary)'
                }}
              >
                <th className="px-5 py-3">Firma / Bayi</th>
                <th className="px-4 py-3">Yetkili &amp; İletişim</th>
                <th className="px-4 py-3">Şehir / Vergi</th>
                <th className="px-4 py-3 text-center">Sipariş</th>
                <th className="px-4 py-3 text-right">Toplam Ciro</th>
                <th className="px-4 py-3">Durum</th>
                <th className="px-5 py-3 text-right">İşlem</th>
              </tr>
            </thead>
            <tbody>
              {loading && dealers.length === 0 ? (
                <tr>
                  <td colSpan={7} className="px-5 py-8 text-center text-sm" style={{ color: 'var(--text-secondary)' }}>
                    Bayiler yükleniyor...
                  </td>
                </tr>
              ) : dealers.length === 0 ? (
                <tr>
                  <td colSpan={7} className="px-5 py-8 text-center text-sm" style={{ color: 'var(--text-secondary)' }}>
                    Kriterlere uygun bayi bulunamadı.
                  </td>
                </tr>
              ) : (
                dealers.map((dealer) => (
                  <tr
                    key={dealer.id}
                    className="border-b last:border-b-0"
                    style={{ borderColor: 'var(--border-color)' }}
                  >
                    <td className="px-5 py-3.5">
                      <div className="flex items-center gap-2.5">
                        <div
                          className="flex h-8 w-8 shrink-0 items-center justify-center"
                          style={{
                            backgroundColor: 'var(--accent-soft)',
                            color: 'var(--accent-primary)',
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          <Building2 className="h-4 w-4" />
                        </div>
                        <div>
                          <p className="font-semibold">{dealer.companyName}</p>
                          <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
                            Kayıt: {formatDateTR(dealer.createdAt)}
                          </p>
                        </div>
                      </div>
                    </td>
                    <td className="px-4 py-3.5">
                      <p className="font-medium">{dealer.fullName}</p>
                      <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
                        {dealer.email}
                      </p>
                      {dealer.phone && (
                        <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
                          {dealer.phone}
                        </p>
                      )}
                    </td>
                    <td className="px-4 py-3.5 text-xs" style={{ color: 'var(--text-secondary)' }}>
                      <p className="font-medium" style={{ color: 'var(--text-primary)' }}>
                        {dealer.city ?? '—'}
                      </p>
                      <p>
                        {dealer.taxOffice ? `${dealer.taxOffice} V.D.` : ''}
                        {dealer.taxNumber ? ` • ${dealer.taxNumber}` : ''}
                      </p>
                    </td>
                    <td className="px-4 py-3.5 text-center font-semibold">{dealer.orderCount}</td>
                    <td className="px-4 py-3.5 text-right font-bold">
                      {formatCurrencyTRY(dealer.totalOrderAmount)}
                    </td>
                    <td className="px-4 py-3.5">
                      <span
                        className="inline-flex items-center px-2.5 py-0.5 text-xs font-semibold"
                        style={{
                          backgroundColor: dealer.isActive
                            ? 'rgba(22, 163, 74, 0.14)'
                            : 'rgba(220, 38, 38, 0.14)',
                          color: dealer.isActive ? '#16a34a' : '#dc2626',
                          borderRadius: 'var(--radius-btn)'
                        }}
                      >
                        {dealer.isActive ? 'Aktif' : 'Pasif'}
                      </span>
                    </td>
                    <td className="px-5 py-3.5 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={() => openEditModal(dealer)}
                          className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 text-xs font-semibold transition hover:opacity-85"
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
                          disabled={busyDealerId === dealer.id}
                          onClick={() => void toggleDealerStatus(dealer)}
                          className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 text-xs font-semibold transition hover:opacity-85 disabled:opacity-50"
                          style={{
                            backgroundColor: 'var(--bg-muted)',
                            borderColor: 'var(--border-color)',
                            color: dealer.isActive ? '#dc2626' : '#16a34a',
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          <Power className="h-3.5 w-3.5" />
                          {dealer.isActive ? 'Pasife Al' : 'Aktifleştir'}
                        </button>
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* Yeni Bayi / Bayi Düzenle Modalı */}
      {modalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4">
          <div
            className="max-h-[90vh] w-full max-w-lg overflow-y-auto border p-6 shadow-xl"
            style={{
              backgroundColor: 'var(--bg-surface)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-card)'
            }}
          >
            <div className="mb-4 flex items-center justify-between">
              <h3 className="text-base font-bold">
                {editingDealer ? 'Bayi Bilgilerini Güncelle' : 'Yeni Bayi Hesabı Oluştur'}
              </h3>
              <button
                type="button"
                onClick={() => setModalOpen(false)}
                className="p-1 hover:opacity-75"
                style={{ color: 'var(--text-secondary)' }}
              >
                <X className="h-5 w-5" />
              </button>
            </div>

            {formError && (
              <div
                className="mb-4 border border-red-300 bg-red-50 px-3 py-2 text-xs text-red-700"
                style={{ borderRadius: 'var(--radius-btn)' }}
              >
                {formError}
              </div>
            )}

            <form onSubmit={handleSave} className="space-y-3.5 text-sm">
              {!editingDealer && (
                <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                  <div>
                    <label className="mb-1 block text-xs font-semibold">E-posta *</label>
                    <input
                      type="email"
                      required
                      maxLength={180}
                      value={form.email}
                      onChange={(e) => setForm({ ...form, email: e.target.value })}
                      className="w-full border px-3 py-2 text-sm outline-none"
                      style={{
                        backgroundColor: 'var(--bg-page)',
                        borderColor: 'var(--border-color)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    />
                  </div>
                  <div>
                    <label className="mb-1 block text-xs font-semibold">Başlangıç Şifresi *</label>
                    <input
                      type="password"
                      required
                      minLength={8}
                      maxLength={128}
                      value={form.password}
                      onChange={(e) => setForm({ ...form, password: e.target.value })}
                      className="w-full border px-3 py-2 text-sm outline-none"
                      style={{
                        backgroundColor: 'var(--bg-page)',
                        borderColor: 'var(--border-color)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    />
                  </div>
                </div>
              )}

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div>
                  <label className="mb-1 block text-xs font-semibold">Firma Unvanı *</label>
                  <input
                    type="text"
                    required
                    maxLength={200}
                    value={form.companyName}
                    onChange={(e) => setForm({ ...form, companyName: e.target.value })}
                    className="w-full border px-3 py-2 text-sm outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  />
                </div>
                <div>
                  <label className="mb-1 block text-xs font-semibold">Yetkili Ad Soyad *</label>
                  <input
                    type="text"
                    required
                    maxLength={120}
                    value={form.fullName}
                    onChange={(e) => setForm({ ...form, fullName: e.target.value })}
                    className="w-full border px-3 py-2 text-sm outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div>
                  <label className="mb-1 block text-xs font-semibold">Telefon</label>
                  <input
                    type="text"
                    maxLength={30}
                    value={form.phone}
                    onChange={(e) => setForm({ ...form, phone: e.target.value })}
                    className="w-full border px-3 py-2 text-sm outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  />
                </div>
                <div>
                  <label className="mb-1 block text-xs font-semibold">Şehir</label>
                  <input
                    type="text"
                    maxLength={80}
                    value={form.city}
                    onChange={(e) => setForm({ ...form, city: e.target.value })}
                    className="w-full border px-3 py-2 text-sm outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div>
                  <label className="mb-1 block text-xs font-semibold">Vergi Dairesi</label>
                  <input
                    type="text"
                    maxLength={100}
                    value={form.taxOffice}
                    onChange={(e) => setForm({ ...form, taxOffice: e.target.value })}
                    className="w-full border px-3 py-2 text-sm outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  />
                </div>
                <div>
                  <label className="mb-1 block text-xs font-semibold">Vergi Numarası</label>
                  <input
                    type="text"
                    maxLength={20}
                    value={form.taxNumber}
                    onChange={(e) => setForm({ ...form, taxNumber: e.target.value })}
                    className="w-full border px-3 py-2 text-sm outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  />
                </div>
              </div>

              <div>
                <label className="mb-1 block text-xs font-semibold">Adres</label>
                <textarea
                  rows={2}
                  maxLength={400}
                  value={form.address}
                  onChange={(e) => setForm({ ...form, address: e.target.value })}
                  className="w-full border px-3 py-2 text-sm outline-none"
                  style={{
                    backgroundColor: 'var(--bg-page)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                />
              </div>

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setModalOpen(false)}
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
                  disabled={saving}
                  className="cursor-pointer px-4 py-2 text-xs font-semibold disabled:opacity-60"
                  style={{
                    backgroundColor: 'var(--accent-primary)',
                    color: 'var(--accent-text)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  {saving ? 'Kaydediliyor...' : editingDealer ? 'Güncelle' : 'Bayi Oluştur'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
