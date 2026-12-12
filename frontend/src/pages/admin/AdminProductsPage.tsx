import { useCallback, useEffect, useState, type ChangeEvent, type FormEvent } from 'react';
import {
  AlertCircle,
  Check,
  ChevronLeft,
  ChevronRight,
  Edit3,
  ImagePlus,
  Package,
  Plus,
  Power,
  Search,
  Trash2,
  X
} from 'lucide-react';
import { apiFetch, ApiError } from '../../services/apiClient';
import type {
  AdminProductDto,
  PagedResult,
  PhoneBrandDto,
  ProductCategoryDto,
  SaveProductPayload
} from '../../types/catalog';
import { formatCurrencyTRY } from '../../utils/formatters';

interface ProductFormState {
  code: string;
  name: string;
  categoryId: number;
  price: string;
  description: string;
  specifications: string;
  isActive: boolean;
  phoneBrandIds: number[];
}

export function AdminProductsPage() {
  const [productsPage, setProductsPage] = useState<PagedResult<AdminProductDto> | null>(null);
  const [brands, setBrands] = useState<PhoneBrandDto[]>([]);
  const [categories, setCategories] = useState<ProductCategoryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Filtreler & Sayfalama
  const [search, setSearch] = useState('');
  const [categoryId, setCategoryId] = useState<string>('');
  const [brandId, setBrandId] = useState<string>('');
  const [statusFilter, setStatusFilter] = useState<'all' | 'active' | 'inactive'>('all');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState<20 | 50 | 100>(20);

  // Modal durumu
  const [modalOpen, setModalOpen] = useState(false);
  const [editingProduct, setEditingProduct] = useState<AdminProductDto | null>(null);
  const [form, setForm] = useState<ProductFormState>({
    code: '',
    name: '',
    categoryId: 0,
    price: '',
    description: '',
    specifications: '',
    isActive: true,
    phoneBrandIds: []
  });
  const [selectedImageFile, setSelectedImageFile] = useState<File | null>(null);
  const [imagePreviewUrl, setImagePreviewUrl] = useState<string | null>(null);
  const [removeExistingImage, setRemoveExistingImage] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [busyId, setBusyId] = useState<string | null>(null);

  // Silme onay modalı
  const [deleteTarget, setDeleteTarget] = useState<AdminProductDto | null>(null);
  const [deleteError, setDeleteError] = useState<string | null>(null);
  const [deleting, setDeleting] = useState(false);

  const loadMasterData = useCallback(async () => {
    const [bList, cList] = await Promise.all([
      apiFetch<PhoneBrandDto[]>('/api/admin/brands'),
      apiFetch<ProductCategoryDto[]>('/api/admin/categories')
    ]);
    setBrands(bList);
    setCategories(cList);
  }, []);

  const loadProducts = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const params = new URLSearchParams();
      params.set('page', String(page));
      params.set('pageSize', String(pageSize));
      if (search.trim()) params.set('search', search.trim());
      if (categoryId) params.set('categoryId', categoryId);
      if (brandId) params.set('brandId', brandId);
      if (statusFilter === 'active') params.set('isActive', 'true');
      if (statusFilter === 'inactive') params.set('isActive', 'false');

      const data = await apiFetch<PagedResult<AdminProductDto>>(`/api/admin/products?${params.toString()}`);
      setProductsPage(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Ürün listesi alınamadı.');
    } finally {
      setLoading(false);
    }
  }, [page, pageSize, search, categoryId, brandId, statusFilter]);

  useEffect(() => {
    void loadMasterData();
  }, [loadMasterData]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void loadProducts();
    }, 200);
    return () => window.clearTimeout(timer);
  }, [loadProducts]);

  useEffect(() => {
    return () => {
      if (imagePreviewUrl && imagePreviewUrl.startsWith('blob:')) {
        URL.revokeObjectURL(imagePreviewUrl);
      }
    };
  }, [imagePreviewUrl]);

  const clearFilters = () => {
    setSearch('');
    setCategoryId('');
    setBrandId('');
    setStatusFilter('all');
    setPage(1);
  };

  const openCreateModal = () => {
    setEditingProduct(null);
    setForm({
      code: '',
      name: '',
      categoryId: categories[0]?.id ?? 0,
      price: '',
      description: '',
      specifications: '',
      isActive: true,
      phoneBrandIds: []
    });
    setSelectedImageFile(null);
    setImagePreviewUrl(null);
    setRemoveExistingImage(false);
    setFormError(null);
    setModalOpen(true);
  };

  const openEditModal = (product: AdminProductDto) => {
    setEditingProduct(product);
    setForm({
      code: product.code,
      name: product.name,
      categoryId: product.categoryId,
      price: String(product.price),
      description: product.description ?? '',
      specifications: product.specifications ?? '',
      isActive: product.isActive,
      phoneBrandIds: product.brands.map((b) => b.id)
    });
    setSelectedImageFile(null);
    setImagePreviewUrl(product.primaryImageUrl);
    setRemoveExistingImage(false);
    setFormError(null);
    setModalOpen(true);
  };

  const toggleBrandSelection = (id: number) => {
    setForm((prev) => ({
      ...prev,
      phoneBrandIds: prev.phoneBrandIds.includes(id)
        ? prev.phoneBrandIds.filter((b) => b !== id)
        : [...prev.phoneBrandIds, id]
    }));
  };

  const handleImageChange = (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;

    if (file.size > 5 * 1024 * 1024) {
      setFormError('Görsel boyutu en fazla 5 MB olabilir.');
      return;
    }

    if (imagePreviewUrl && imagePreviewUrl.startsWith('blob:')) {
      URL.revokeObjectURL(imagePreviewUrl);
    }

    setFormError(null);
    setSelectedImageFile(file);
    setRemoveExistingImage(false);
    setImagePreviewUrl(URL.createObjectURL(file));
  };

  const handleClearImage = () => {
    if (imagePreviewUrl && imagePreviewUrl.startsWith('blob:')) {
      URL.revokeObjectURL(imagePreviewUrl);
    }
    setSelectedImageFile(null);
    setImagePreviewUrl(null);
    if (editingProduct?.primaryImageUrl) {
      setRemoveExistingImage(true);
    }
  };

  const handleSave = async (e: FormEvent) => {
    e.preventDefault();
    setFormError(null);

    if (form.phoneBrandIds.length === 0) {
      setFormError('Lütfen en az bir telefon markası seçiniz.');
      return;
    }

    const parsedPrice = Number(form.price.replace(',', '.'));
    if (Number.isNaN(parsedPrice) || parsedPrice <= 0) {
      setFormError("Lütfen 0'dan büyük geçerli bir fiyat giriniz.");
      return;
    }

    setSaving(true);
    try {
      const payload: SaveProductPayload = {
        code: form.code.trim(),
        name: form.name.trim(),
        categoryId: form.categoryId,
        price: parsedPrice,
        description: form.description.trim() || undefined,
        specifications: form.specifications.trim() || undefined,
        isActive: form.isActive,
        phoneBrandIds: form.phoneBrandIds
      };

      let savedProduct: AdminProductDto;
      if (editingProduct) {
        savedProduct = await apiFetch<AdminProductDto>(`/api/admin/products/${editingProduct.id}`, {
          method: 'PUT',
          body: JSON.stringify(payload)
        });
      } else {
        savedProduct = await apiFetch<AdminProductDto>('/api/admin/products', {
          method: 'POST',
          body: JSON.stringify(payload)
        });
      }

      if (selectedImageFile) {
        const fd = new FormData();
        fd.append('file', selectedImageFile);
        await apiFetch<AdminProductDto>(`/api/admin/products/${savedProduct.id}/image`, {
          method: 'POST',
          body: fd
        });
      } else if (editingProduct && removeExistingImage && editingProduct.primaryImageUrl) {
        await apiFetch<AdminProductDto>(`/api/admin/products/${savedProduct.id}/image`, {
          method: 'DELETE'
        });
      }

      setModalOpen(false);
      await loadProducts();
    } catch (err) {
      setFormError(err instanceof ApiError ? err.message : 'Ürün kaydedilirken hata oluştu.');
    } finally {
      setSaving(false);
    }
  };

  const toggleStatus = async (product: AdminProductDto) => {
    setBusyId(product.id);
    try {
      const updated = await apiFetch<AdminProductDto>(`/api/admin/products/${product.id}/status`, {
        method: 'PATCH',
        body: JSON.stringify({ isActive: !product.isActive })
      });
      setProductsPage((prev) =>
        prev
          ? { ...prev, items: prev.items.map((p) => (p.id === product.id ? updated : p)) }
          : prev
      );
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Ürün durumu değiştirilemedi.');
    } finally {
      setBusyId(null);
    }
  };

  const confirmDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    setDeleteError(null);
    try {
      await apiFetch<void>(`/api/admin/products/${deleteTarget.id}`, { method: 'DELETE' });
      setDeleteTarget(null);
      await loadProducts();
    } catch (err) {
      setDeleteError(err instanceof ApiError ? err.message : 'Ürün silinemedi.');
    } finally {
      setDeleting(false);
    }
  };

  const items = productsPage?.items ?? [];

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-lg font-bold sm:text-xl">Ürün Kataloğu &amp; Marka Eşleştirme</h2>
          <p className="text-xs sm:text-sm" style={{ color: 'var(--text-secondary)' }}>
            Ürün ekleme, çoklu telefon markası seçimi, fiyatlandırma ve güvenli WebP görsel yükleme.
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
          Yeni Ürün Ekle
        </button>
      </div>

      {/* Filtre Çubuğu */}
      <div
        className="grid grid-cols-1 gap-3 border p-4 md:grid-cols-12 md:items-center"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div className="relative md:col-span-4">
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
            placeholder="Kod, ad, açıklama veya özellik ara..."
            className="w-full border py-2 pr-3 pl-9 text-sm outline-none"
            style={{
              backgroundColor: 'var(--bg-page)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-btn)'
            }}
          />
        </div>

        <div className="md:col-span-2">
          <select
            value={brandId}
            onChange={(e) => {
              setBrandId(e.target.value);
              setPage(1);
            }}
            className="w-full border px-3 py-2 text-sm outline-none"
            style={{
              backgroundColor: 'var(--bg-page)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-btn)'
            }}
          >
            <option value="">Tüm Markalar</option>
            {brands.map((b) => (
              <option key={b.id} value={b.id}>
                {b.name}
              </option>
            ))}
          </select>
        </div>

        <div className="md:col-span-2">
          <select
            value={categoryId}
            onChange={(e) => {
              setCategoryId(e.target.value);
              setPage(1);
            }}
            className="w-full border px-3 py-2 text-sm outline-none"
            style={{
              backgroundColor: 'var(--bg-page)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-btn)'
            }}
          >
            <option value="">Tüm Kategoriler</option>
            {categories.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </div>

        <div className="md:col-span-2">
          <select
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value as 'all' | 'active' | 'inactive');
              setPage(1);
            }}
            className="w-full border px-3 py-2 text-sm outline-none"
            style={{
              backgroundColor: 'var(--bg-page)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-btn)'
            }}
          >
            <option value="all">Durum: Tümü</option>
            <option value="active">Sadece Aktif</option>
            <option value="inactive">Sadece Pasif</option>
          </select>
        </div>

        <div className="flex items-center justify-between gap-2 md:col-span-2 md:justify-end">
          <select
            aria-label="Sayfa başına ürün"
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

          <button
            type="button"
            onClick={clearFilters}
            className="cursor-pointer border px-2.5 py-2 text-xs font-semibold"
            style={{
              backgroundColor: 'var(--bg-muted)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-btn)'
            }}
          >
            Temizle
          </button>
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

      {/* Ürün Tablosu */}
      <div
        className="overflow-hidden border shadow-xs"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div className="overflow-x-auto">
          <table className="w-full min-w-[900px] text-left text-sm">
            <thead>
              <tr
                className="border-b text-xs font-semibold"
                style={{
                  backgroundColor: 'var(--bg-muted)',
                  borderColor: 'var(--border-color)',
                  color: 'var(--text-secondary)'
                }}
              >
                <th className="px-5 py-3">Ürün</th>
                <th className="px-4 py-3">Kategori</th>
                <th className="px-4 py-3">İlişkili Telefon Markaları</th>
                <th className="px-4 py-3 text-right">Fiyat</th>
                <th className="px-4 py-3">Durum</th>
                <th className="px-5 py-3 text-right">İşlemler</th>
              </tr>
            </thead>
            <tbody>
              {loading && items.length === 0 ? (
                <tr>
                  <td colSpan={6} className="px-5 py-8 text-center" style={{ color: 'var(--text-secondary)' }}>
                    Ürünler yükleniyor...
                  </td>
                </tr>
              ) : items.length === 0 ? (
                <tr>
                  <td colSpan={6} className="px-5 py-8 text-center" style={{ color: 'var(--text-secondary)' }}>
                    Filtre kriterlerine uygun ürün bulunamadı.
                  </td>
                </tr>
              ) : (
                items.map((product) => (
                  <tr
                    key={product.id}
                    className="border-b last:border-b-0"
                    style={{ borderColor: 'var(--border-color)' }}
                  >
                    <td className="px-5 py-3">
                      <div className="flex items-center gap-3">
                        <div
                          className="flex h-12 w-12 shrink-0 items-center justify-center overflow-hidden border"
                          style={{
                            backgroundColor: 'var(--bg-muted)',
                            borderColor: 'var(--border-color)',
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          {product.primaryImageUrl ? (
                            <img
                              src={product.primaryImageUrl}
                              alt={product.name}
                              loading="lazy"
                              decoding="async"
                              className="h-full w-full object-cover"
                            />
                          ) : (
                            <Package className="h-5 w-5" style={{ color: 'var(--text-secondary)' }} />
                          )}
                        </div>
                        <div>
                          <p className="font-semibold">{product.name}</p>
                          <p className="text-xs font-mono" style={{ color: 'var(--accent-primary)' }}>
                            {product.code}
                          </p>
                        </div>
                      </div>
                    </td>
                    <td className="px-4 py-3 text-xs font-medium" style={{ color: 'var(--text-secondary)' }}>
                      {product.categoryName}
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex flex-wrap gap-1">
                        {product.brands.map((b) => (
                          <span
                            key={b.id}
                            className="px-2 py-0.5 text-[11px] font-semibold"
                            style={{
                              backgroundColor: 'var(--accent-soft)',
                              color: 'var(--accent-primary)',
                              borderRadius: 'var(--radius-btn)'
                            }}
                          >
                            {b.name}
                          </span>
                        ))}
                      </div>
                    </td>
                    <td className="px-4 py-3 text-right font-bold">
                      {formatCurrencyTRY(product.price)}
                    </td>
                    <td className="px-4 py-3">
                      <span
                        className="inline-flex items-center px-2.5 py-0.5 text-xs font-semibold"
                        style={{
                          backgroundColor: product.isActive
                            ? 'rgba(22, 163, 74, 0.14)'
                            : 'rgba(220, 38, 38, 0.14)',
                          color: product.isActive ? '#16a34a' : '#dc2626',
                          borderRadius: 'var(--radius-btn)'
                        }}
                      >
                        {product.isActive ? 'Aktif' : 'Pasif'}
                      </span>
                    </td>
                    <td className="px-5 py-3 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={() => openEditModal(product)}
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
                          disabled={busyId === product.id}
                          onClick={() => void toggleStatus(product)}
                          className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 text-xs font-semibold disabled:opacity-50"
                          style={{
                            backgroundColor: 'var(--bg-muted)',
                            borderColor: 'var(--border-color)',
                            color: product.isActive ? '#dc2626' : '#16a34a',
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          <Power className="h-3.5 w-3.5" />
                          {product.isActive ? 'Pasif' : 'Aktif'}
                        </button>
                        <button
                          type="button"
                          aria-label={`${product.name} sil`}
                          onClick={() => {
                            setDeleteError(null);
                            setDeleteTarget(product);
                          }}
                          className="inline-flex cursor-pointer items-center border px-2 py-1 text-xs font-semibold text-red-600"
                          style={{
                            backgroundColor: 'var(--bg-muted)',
                            borderColor: 'var(--border-color)',
                            borderRadius: 'var(--radius-btn)'
                          }}
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </button>
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {/* Sayfalama Çubuğu */}
        {productsPage && (
          <div
            className="flex flex-wrap items-center justify-between gap-3 border-t px-5 py-3 text-xs"
            style={{ borderColor: 'var(--border-color)', color: 'var(--text-secondary)' }}
          >
            <span>
              Toplam <strong>{productsPage.totalCount}</strong> ürün • Sayfa{' '}
              <strong>{productsPage.page}</strong> / <strong>{Math.max(1, productsPage.totalPages)}</strong>
            </span>

            <div className="flex items-center gap-1.5">
              <button
                type="button"
                disabled={productsPage.page <= 1}
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 font-semibold disabled:cursor-not-allowed disabled:opacity-50"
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
                disabled={productsPage.page >= productsPage.totalPages}
                onClick={() => setPage((p) => p + 1)}
                className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 font-semibold disabled:cursor-not-allowed disabled:opacity-50"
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

      {/* Ürün Ekle / Düzenle Modalı */}
      {modalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4">
          <div
            className="max-h-[92vh] w-full max-w-2xl overflow-y-auto border p-6 shadow-xl"
            style={{
              backgroundColor: 'var(--bg-surface)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-card)'
            }}
          >
            <div className="mb-4 flex items-center justify-between">
              <h3 className="text-base font-bold">
                {editingProduct ? `Ürünü Düzenle (${editingProduct.code})` : 'Yeni Ürün Tanımla'}
              </h3>
              <button
                type="button"
                onClick={() => setModalOpen(false)}
                className="p-1"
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

            <form onSubmit={handleSave} className="space-y-4 text-sm">
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
                <div>
                  <label className="mb-1 block text-xs font-semibold">Ürün Kodu *</label>
                  <input
                    type="text"
                    required
                    maxLength={60}
                    value={form.code}
                    onChange={(e) => setForm({ ...form, code: e.target.value })}
                    placeholder="B2B-SARJ-007"
                    className="w-full border px-3 py-2 text-sm uppercase outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  />
                </div>
                <div className="sm:col-span-2">
                  <label className="mb-1 block text-xs font-semibold">Ürün Adı *</label>
                  <input
                    type="text"
                    required
                    maxLength={200}
                    value={form.name}
                    onChange={(e) => setForm({ ...form, name: e.target.value })}
                    className="w-full border px-3 py-2 text-sm outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
                <div className="sm:col-span-2">
                  <label className="mb-1 block text-xs font-semibold">Kategori *</label>
                  <select
                    required
                    value={form.categoryId}
                    onChange={(e) => setForm({ ...form, categoryId: Number(e.target.value) })}
                    className="w-full border px-3 py-2 text-sm outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  >
                    {categories.map((c) => (
                      <option key={c.id} value={c.id}>
                        {c.name}
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="mb-1 block text-xs font-semibold">Fiyat (₺) *</label>
                  <input
                    type="number"
                    step="0.01"
                    min="0.01"
                    required
                    value={form.price}
                    onChange={(e) => setForm({ ...form, price: e.target.value })}
                    className="w-full border px-3 py-2 text-sm outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  />
                </div>
              </div>

              {/* Çoklu Telefon Markası Seçimi */}
              <div>
                <div className="mb-1.5 flex items-center justify-between">
                  <label className="text-xs font-semibold">
                    İlişkili Telefon Markaları ({form.phoneBrandIds.length} seçili) *
                  </label>
                  <div className="flex gap-2 text-[11px]">
                    <button
                      type="button"
                      onClick={() => setForm({ ...form, phoneBrandIds: brands.map((b) => b.id) })}
                      className="cursor-pointer font-semibold hover:underline"
                      style={{ color: 'var(--accent-primary)' }}
                    >
                      Tümünü Seç
                    </button>
                    <button
                      type="button"
                      onClick={() => setForm({ ...form, phoneBrandIds: [] })}
                      className="cursor-pointer font-semibold hover:underline"
                      style={{ color: 'var(--text-secondary)' }}
                    >
                      Temizle
                    </button>
                  </div>
                </div>
                <div
                  className="flex flex-wrap gap-2 border p-3"
                  style={{
                    backgroundColor: 'var(--bg-page)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  {brands.map((brand) => {
                    const selected = form.phoneBrandIds.includes(brand.id);
                    return (
                      <button
                        key={brand.id}
                        type="button"
                        onClick={() => toggleBrandSelection(brand.id)}
                        className="inline-flex cursor-pointer items-center gap-1.5 border px-3 py-1.5 text-xs font-semibold transition"
                        style={{
                          backgroundColor: selected ? 'var(--accent-primary)' : 'var(--bg-surface)',
                          color: selected ? 'var(--accent-text)' : 'var(--text-primary)',
                          borderColor: selected ? 'var(--accent-primary)' : 'var(--border-color)',
                          borderRadius: 'var(--radius-btn)'
                        }}
                      >
                        {selected && <Check className="h-3.5 w-3.5" />}
                        <span>{brand.name}</span>
                      </button>
                    );
                  })}
                </div>
              </div>

              {/* Ürün Görseli Yükleme */}
              <div>
                <label className="mb-1.5 block text-xs font-semibold">
                  Ürün Görseli (JPG, PNG veya WebP • Maks. 5 MB • Otomatik WebP Optimizasyon)
                </label>
                <div
                  className="flex flex-wrap items-center gap-4 border p-3"
                  style={{
                    backgroundColor: 'var(--bg-page)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  <div
                    className="flex h-20 w-20 shrink-0 items-center justify-center overflow-hidden border"
                    style={{
                      backgroundColor: 'var(--bg-surface)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  >
                    {imagePreviewUrl ? (
                      <img src={imagePreviewUrl} alt="Önizleme" className="h-full w-full object-cover" />
                    ) : (
                      <ImagePlus className="h-6 w-6" style={{ color: 'var(--text-secondary)' }} />
                    )}
                  </div>

                  <div className="flex flex-1 flex-wrap items-center gap-2">
                    <label
                      className="inline-flex cursor-pointer items-center gap-1.5 border px-3 py-1.5 text-xs font-semibold"
                      style={{
                        backgroundColor: 'var(--bg-surface)',
                        borderColor: 'var(--border-color)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      <ImagePlus className="h-3.5 w-3.5" />
                      <span>Görsel Seç</span>
                      <input
                        type="file"
                        accept=".jpg,.jpeg,.png,.webp,image/jpeg,image/png,image/webp"
                        onChange={handleImageChange}
                        className="hidden"
                      />
                    </label>

                    {imagePreviewUrl && (
                      <button
                        type="button"
                        onClick={handleClearImage}
                        className="cursor-pointer border px-3 py-1.5 text-xs font-semibold text-red-600"
                        style={{
                          backgroundColor: 'var(--bg-surface)',
                          borderColor: 'var(--border-color)',
                          borderRadius: 'var(--radius-btn)'
                        }}
                      >
                        Görseli Kaldır
                      </button>
                    )}
                  </div>
                </div>
              </div>

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div>
                  <label className="mb-1 block text-xs font-semibold">Açıklama</label>
                  <textarea
                    rows={3}
                    maxLength={2000}
                    value={form.description}
                    onChange={(e) => setForm({ ...form, description: e.target.value })}
                    className="w-full border px-3 py-2 text-sm outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  />
                </div>
                <div>
                  <label className="mb-1 block text-xs font-semibold">Ürün Özellikleri</label>
                  <textarea
                    rows={3}
                    maxLength={2000}
                    value={form.specifications}
                    onChange={(e) => setForm({ ...form, specifications: e.target.value })}
                    placeholder="Örn: Tip: USB-C, Hızlı Şarj: 45W PD"
                    className="w-full border px-3 py-2 text-sm outline-none"
                    style={{
                      backgroundColor: 'var(--bg-page)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  />
                </div>
              </div>

              <label className="inline-flex cursor-pointer items-center gap-2 text-xs font-semibold">
                <input
                  type="checkbox"
                  checked={form.isActive}
                  onChange={(e) => setForm({ ...form, isActive: e.target.checked })}
                />
                <span>Bayi kataloğunda satışa açık (Aktif)</span>
              </label>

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
                  {saving ? 'Kaydediliyor...' : editingProduct ? 'Güncelle' : 'Ürünü Kaydet'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Silme Onay Modalı */}
      {deleteTarget && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4">
          <div
            className="w-full max-w-md border p-6 shadow-xl"
            style={{
              backgroundColor: 'var(--bg-surface)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-card)'
            }}
          >
            <h3 className="text-base font-bold">Ürünü Sil</h3>
            <p className="mt-2 text-sm" style={{ color: 'var(--text-secondary)' }}>
              <strong>{deleteTarget.name}</strong> ({deleteTarget.code}) ürününü kalıcı olarak silmek istediğinize emin misiniz?
            </p>
            {deleteError && (
              <div
                className="mt-3 border border-red-300 bg-red-50 px-3 py-2 text-xs text-red-700"
                style={{ borderRadius: 'var(--radius-btn)' }}
              >
                {deleteError}
              </div>
            )}
            <div className="mt-5 flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setDeleteTarget(null)}
                className="cursor-pointer border px-4 py-2 text-xs font-semibold"
                style={{
                  backgroundColor: 'var(--bg-muted)',
                  borderColor: 'var(--border-color)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                Vazgeç
              </button>
              <button
                type="button"
                disabled={deleting}
                onClick={() => void confirmDelete()}
                className="cursor-pointer bg-red-600 px-4 py-2 text-xs font-semibold text-white disabled:opacity-60"
                style={{ borderRadius: 'var(--radius-btn)' }}
              >
                {deleting ? 'Siliniyor...' : 'Evet, Sil'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
