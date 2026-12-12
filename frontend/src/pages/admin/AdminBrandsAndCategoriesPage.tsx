import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { AlertCircle, Edit3, FolderTree, Plus, Power, Smartphone, X } from 'lucide-react';
import { apiFetch, ApiError } from '../../services/apiClient';
import type { PhoneBrandDto, ProductCategoryDto } from '../../types/catalog';

type ActiveTab = 'brands' | 'categories';

export function AdminBrandsAndCategoriesPage() {
  const [tab, setTab] = useState<ActiveTab>('brands');
  const [brands, setBrands] = useState<PhoneBrandDto[]>([]);
  const [categories, setCategories] = useState<ProductCategoryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Marka modalı
  const [brandModalOpen, setBrandModalOpen] = useState(false);
  const [editingBrand, setEditingBrand] = useState<PhoneBrandDto | null>(null);
  const [brandName, setBrandName] = useState('');
  const [brandOrder, setBrandOrder] = useState('1');
  const [brandActive, setBrandActive] = useState(true);

  // Kategori modalı
  const [catModalOpen, setCatModalOpen] = useState(false);
  const [editingCategory, setEditingCategory] = useState<ProductCategoryDto | null>(null);
  const [catName, setCatName] = useState('');
  const [catActive, setCatActive] = useState(true);

  const [modalError, setModalError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const loadAll = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [bData, cData] = await Promise.all([
        apiFetch<PhoneBrandDto[]>('/api/admin/brands'),
        apiFetch<ProductCategoryDto[]>('/api/admin/categories')
      ]);
      setBrands(bData);
      setCategories(cData);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Veriler alınamadı.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadAll();
  }, [loadAll]);

  const openBrandModal = (brand?: PhoneBrandDto) => {
    setEditingBrand(brand ?? null);
    setBrandName(brand?.name ?? '');
    setBrandOrder(String(brand?.displayOrder ?? brands.length + 1));
    setBrandActive(brand?.isActive ?? true);
    setModalError(null);
    setBrandModalOpen(true);
  };

  const openCategoryModal = (cat?: ProductCategoryDto) => {
    setEditingCategory(cat ?? null);
    setCatName(cat?.name ?? '');
    setCatActive(cat?.isActive ?? true);
    setModalError(null);
    setCatModalOpen(true);
  };

  const handleSaveBrand = async (e: FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setModalError(null);
    try {
      const payload = {
        name: brandName.trim(),
        displayOrder: Number(brandOrder) || 0,
        isActive: brandActive
      };
      if (editingBrand) {
        await apiFetch<PhoneBrandDto>(`/api/admin/brands/${editingBrand.id}`, {
          method: 'PUT',
          body: JSON.stringify(payload)
        });
      } else {
        await apiFetch<PhoneBrandDto>('/api/admin/brands', {
          method: 'POST',
          body: JSON.stringify(payload)
        });
      }
      setBrandModalOpen(false);
      await loadAll();
    } catch (err) {
      setModalError(err instanceof ApiError ? err.message : 'Marka kaydedilemedi.');
    } finally {
      setSaving(false);
    }
  };

  const handleSaveCategory = async (e: FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setModalError(null);
    try {
      const payload = {
        name: catName.trim(),
        isActive: catActive
      };
      if (editingCategory) {
        await apiFetch<ProductCategoryDto>(`/api/admin/categories/${editingCategory.id}`, {
          method: 'PUT',
          body: JSON.stringify(payload)
        });
      } else {
        await apiFetch<ProductCategoryDto>('/api/admin/categories', {
          method: 'POST',
          body: JSON.stringify(payload)
        });
      }
      setCatModalOpen(false);
      await loadAll();
    } catch (err) {
      setModalError(err instanceof ApiError ? err.message : 'Kategori kaydedilemedi.');
    } finally {
      setSaving(false);
    }
  };

  const toggleBrandStatus = async (b: PhoneBrandDto) => {
    const updated = await apiFetch<PhoneBrandDto>(`/api/admin/brands/${b.id}/status`, {
      method: 'PATCH',
      body: JSON.stringify({ isActive: !b.isActive })
    });
    setBrands((prev) => prev.map((x) => (x.id === b.id ? updated : x)));
  };

  const toggleCategoryStatus = async (c: ProductCategoryDto) => {
    const updated = await apiFetch<ProductCategoryDto>(`/api/admin/categories/${c.id}/status`, {
      method: 'PATCH',
      body: JSON.stringify({ isActive: !c.isActive })
    });
    setCategories((prev) => prev.map((x) => (x.id === c.id ? updated : x)));
  };

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-lg font-bold sm:text-xl">Telefon Markaları &amp; Ürün Kategorileri</h2>
          <p className="text-xs sm:text-sm" style={{ color: 'var(--text-secondary)' }}>
            Ürünlerle çoktan-çoğa eşleşen telefon markalarını ve ürün kategorilerini yönetin.
          </p>
        </div>

        <button
          type="button"
          onClick={() => (tab === 'brands' ? openBrandModal() : openCategoryModal())}
          className="inline-flex cursor-pointer items-center gap-2 px-4 py-2 text-xs font-semibold shadow-xs transition hover:opacity-90"
          style={{
            backgroundColor: 'var(--accent-primary)',
            color: 'var(--accent-text)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <Plus className="h-4 w-4" />
          {tab === 'brands' ? 'Yeni Marka Ekle' : 'Yeni Kategori Ekle'}
        </button>
      </div>

      {/* Sekmeler */}
      <div className="flex gap-2">
        <button
          type="button"
          onClick={() => setTab('brands')}
          className="inline-flex cursor-pointer items-center gap-2 border px-4 py-2 text-xs font-semibold"
          style={{
            backgroundColor: tab === 'brands' ? 'var(--accent-soft)' : 'var(--bg-surface)',
            borderColor: tab === 'brands' ? 'var(--accent-primary)' : 'var(--border-color)',
            color: tab === 'brands' ? 'var(--accent-primary)' : 'var(--text-secondary)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <Smartphone className="h-4 w-4" />
          Telefon Markaları ({brands.length})
        </button>

        <button
          type="button"
          onClick={() => setTab('categories')}
          className="inline-flex cursor-pointer items-center gap-2 border px-4 py-2 text-xs font-semibold"
          style={{
            backgroundColor: tab === 'categories' ? 'var(--accent-soft)' : 'var(--bg-surface)',
            borderColor: tab === 'categories' ? 'var(--accent-primary)' : 'var(--border-color)',
            color: tab === 'categories' ? 'var(--accent-primary)' : 'var(--text-secondary)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <FolderTree className="h-4 w-4" />
          Ürün Kategorileri ({categories.length})
        </button>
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

      <div
        className="overflow-hidden border shadow-xs"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div className="overflow-x-auto">
          {tab === 'brands' ? (
            <table className="w-full min-w-[640px] text-left text-sm">
              <thead>
                <tr
                  className="border-b text-xs font-semibold"
                  style={{
                    backgroundColor: 'var(--bg-muted)',
                    borderColor: 'var(--border-color)',
                    color: 'var(--text-secondary)'
                  }}
                >
                  <th className="px-5 py-3">Sıra</th>
                  <th className="px-4 py-3">Marka Adı</th>
                  <th className="px-4 py-3">Slug</th>
                  <th className="px-4 py-3 text-center">Ürün Sayısı</th>
                  <th className="px-4 py-3">Durum</th>
                  <th className="px-5 py-3 text-right">İşlem</th>
                </tr>
              </thead>
              <tbody>
                {loading && brands.length === 0 ? (
                  <tr>
                    <td colSpan={6} className="px-5 py-8 text-center" style={{ color: 'var(--text-secondary)' }}>
                      Markalar yükleniyor...
                    </td>
                  </tr>
                ) : (
                  brands.map((brand) => (
                    <tr
                      key={brand.id}
                      className="border-b last:border-b-0"
                      style={{ borderColor: 'var(--border-color)' }}
                    >
                      <td className="px-5 py-3 font-mono text-xs">{brand.displayOrder}</td>
                      <td className="px-4 py-3 font-semibold">{brand.name}</td>
                      <td className="px-4 py-3 text-xs" style={{ color: 'var(--text-secondary)' }}>
                        {brand.slug}
                      </td>
                      <td className="px-4 py-3 text-center font-semibold">{brand.productCount}</td>
                      <td className="px-4 py-3">
                        <span
                          className="inline-flex px-2.5 py-0.5 text-xs font-semibold"
                          style={{
                            backgroundColor: brand.isActive
                              ? 'rgba(22, 163, 74, 0.14)'
                              : 'rgba(220, 38, 38, 0.14)',
                            color: brand.isActive ? '#16a34a' : '#dc2626',
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          {brand.isActive ? 'Aktif' : 'Pasif'}
                        </span>
                      </td>
                      <td className="px-5 py-3 text-right">
                        <div className="inline-flex gap-1.5">
                          <button
                            type="button"
                            onClick={() => openBrandModal(brand)}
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
                            onClick={() => void toggleBrandStatus(brand)}
                            className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 text-xs font-semibold"
                            style={{
                              backgroundColor: 'var(--bg-muted)',
                              borderColor: 'var(--border-color)',
                              color: brand.isActive ? '#dc2626' : '#16a34a',
                              borderRadius: 'var(--radius-btn)'
                            }}
                          >
                            <Power className="h-3.5 w-3.5" />
                            {brand.isActive ? 'Pasife Al' : 'Aktifleştir'}
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          ) : (
            <table className="w-full min-w-[600px] text-left text-sm">
              <thead>
                <tr
                  className="border-b text-xs font-semibold"
                  style={{
                    backgroundColor: 'var(--bg-muted)',
                    borderColor: 'var(--border-color)',
                    color: 'var(--text-secondary)'
                  }}
                >
                  <th className="px-5 py-3">Kategori Adı</th>
                  <th className="px-4 py-3">Slug</th>
                  <th className="px-4 py-3 text-center">Ürün Sayısı</th>
                  <th className="px-4 py-3">Durum</th>
                  <th className="px-5 py-3 text-right">İşlem</th>
                </tr>
              </thead>
              <tbody>
                {loading && categories.length === 0 ? (
                  <tr>
                    <td colSpan={5} className="px-5 py-8 text-center" style={{ color: 'var(--text-secondary)' }}>
                      Kategoriler yükleniyor...
                    </td>
                  </tr>
                ) : (
                  categories.map((cat) => (
                    <tr
                      key={cat.id}
                      className="border-b last:border-b-0"
                      style={{ borderColor: 'var(--border-color)' }}
                    >
                      <td className="px-5 py-3 font-semibold">{cat.name}</td>
                      <td className="px-4 py-3 text-xs" style={{ color: 'var(--text-secondary)' }}>
                        {cat.slug}
                      </td>
                      <td className="px-4 py-3 text-center font-semibold">{cat.productCount}</td>
                      <td className="px-4 py-3">
                        <span
                          className="inline-flex px-2.5 py-0.5 text-xs font-semibold"
                          style={{
                            backgroundColor: cat.isActive
                              ? 'rgba(22, 163, 74, 0.14)'
                              : 'rgba(220, 38, 38, 0.14)',
                            color: cat.isActive ? '#16a34a' : '#dc2626',
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          {cat.isActive ? 'Aktif' : 'Pasif'}
                        </span>
                      </td>
                      <td className="px-5 py-3 text-right">
                        <div className="inline-flex gap-1.5">
                          <button
                            type="button"
                            onClick={() => openCategoryModal(cat)}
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
                            onClick={() => void toggleCategoryStatus(cat)}
                            className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 text-xs font-semibold"
                            style={{
                              backgroundColor: 'var(--bg-muted)',
                              borderColor: 'var(--border-color)',
                              color: cat.isActive ? '#dc2626' : '#16a34a',
                              borderRadius: 'var(--radius-btn)'
                            }}
                          >
                            <Power className="h-3.5 w-3.5" />
                            {cat.isActive ? 'Pasife Al' : 'Aktifleştir'}
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          )}
        </div>
      </div>

      {/* Marka Ekle/Düzenle Modal */}
      {brandModalOpen && (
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
                {editingBrand ? 'Telefon Markasını Düzenle' : 'Yeni Telefon Markası'}
              </h3>
              <button type="button" onClick={() => setBrandModalOpen(false)}>
                <X className="h-5 w-5" />
              </button>
            </div>

            {modalError && (
              <div className="mb-3 border border-red-300 bg-red-50 px-3 py-2 text-xs text-red-700">
                {modalError}
              </div>
            )}

            <form onSubmit={handleSaveBrand} className="space-y-3 text-sm">
              <div>
                <label className="mb-1 block text-xs font-semibold">Marka Adı *</label>
                <input
                  type="text"
                  required
                  maxLength={80}
                  value={brandName}
                  onChange={(e) => setBrandName(e.target.value)}
                  className="w-full border px-3 py-2 outline-none"
                  style={{
                    backgroundColor: 'var(--bg-page)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold">Sıra Numarası</label>
                <input
                  type="number"
                  min={0}
                  max={9999}
                  value={brandOrder}
                  onChange={(e) => setBrandOrder(e.target.value)}
                  className="w-full border px-3 py-2 outline-none"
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
                  checked={brandActive}
                  onChange={(e) => setBrandActive(e.target.checked)}
                />
                <span>Aktif</span>
              </label>

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setBrandModalOpen(false)}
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
                  className="cursor-pointer px-4 py-2 text-xs font-semibold"
                  style={{
                    backgroundColor: 'var(--accent-primary)',
                    color: 'var(--accent-text)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  {saving ? 'Kaydediliyor...' : 'Kaydet'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Kategori Ekle/Düzenle Modal */}
      {catModalOpen && (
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
                {editingCategory ? 'Kategoriyi Düzenle' : 'Yeni Ürün Kategorisi'}
              </h3>
              <button type="button" onClick={() => setCatModalOpen(false)}>
                <X className="h-5 w-5" />
              </button>
            </div>

            {modalError && (
              <div className="mb-3 border border-red-300 bg-red-50 px-3 py-2 text-xs text-red-700">
                {modalError}
              </div>
            )}

            <form onSubmit={handleSaveCategory} className="space-y-3 text-sm">
              <div>
                <label className="mb-1 block text-xs font-semibold">Kategori Adı *</label>
                <input
                  type="text"
                  required
                  maxLength={100}
                  value={catName}
                  onChange={(e) => setCatName(e.target.value)}
                  className="w-full border px-3 py-2 outline-none"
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
                  checked={catActive}
                  onChange={(e) => setCatActive(e.target.checked)}
                />
                <span>Aktif</span>
              </label>

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setCatModalOpen(false)}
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
                  className="cursor-pointer px-4 py-2 text-xs font-semibold"
                  style={{
                    backgroundColor: 'var(--accent-primary)',
                    color: 'var(--accent-text)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  {saving ? 'Kaydediliyor...' : 'Kaydet'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
