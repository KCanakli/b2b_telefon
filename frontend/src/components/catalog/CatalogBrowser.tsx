import { useCallback, useEffect, useState } from 'react';
import {
  AlertCircle,
  ChevronLeft,
  ChevronRight,
  Eye,
  FilterX,
  LayoutGrid,
  List,
  Package,
  Search,
  ShoppingCart,
  SlidersHorizontal,
  X
} from 'lucide-react';
import { apiFetch, ApiError } from '../../services/apiClient';
import type { PagedResult } from '../../types/catalog';
import type {
  CatalogFilterOptionsDto,
  CatalogProductDto,
  CatalogSortKey
} from '../../types/browse';
import { formatCurrencyTRY } from '../../utils/formatters';
import { ProductDetailModal } from './ProductDetailModal';

const VIEW_STORAGE_KEY = 'b2b_catalog_view';

interface CatalogBrowserProps {
  allowStatusFilter?: boolean;
  onAddToCart?: (product: CatalogProductDto, quantity: number) => void;
}

export function CatalogBrowser({ allowStatusFilter = false, onAddToCart }: CatalogBrowserProps) {
  const [filtersMeta, setFiltersMeta] = useState<CatalogFilterOptionsDto | null>(null);
  const [pageData, setPageData] = useState<PagedResult<CatalogProductDto> | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [viewMode, setViewMode] = useState<'grid' | 'table'>(() => {
    const saved = localStorage.getItem(VIEW_STORAGE_KEY);
    return saved === 'table' ? 'table' : 'grid';
  });

  // Filtreler
  const [search, setSearch] = useState('');
  const [selectedBrandIds, setSelectedBrandIds] = useState<number[]>([]);
  const [categoryId, setCategoryId] = useState<string>('');
  const [minPrice, setMinPrice] = useState('');
  const [maxPrice, setMaxPrice] = useState('');
  const [statusFilter, setStatusFilter] = useState<'all' | 'active' | 'inactive'>('all');
  const [sortBy, setSortBy] = useState<CatalogSortKey>('newest');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState<20 | 50 | 100>(20);
  const [mobileFiltersOpen, setMobileFiltersOpen] = useState(false);

  const [detailProduct, setDetailProduct] = useState<CatalogProductDto | null>(null);

  useEffect(() => {
    localStorage.setItem(VIEW_STORAGE_KEY, viewMode);
  }, [viewMode]);

  useEffect(() => {
    let active = true;
    apiFetch<CatalogFilterOptionsDto>('/api/catalog/filters')
      .then((res) => {
        if (active) setFiltersMeta(res);
      })
      .catch(() => {
        // Filtre metadata hatası ürün sorgusundan bağımsızdır
      });

    return () => {
      active = false;
    };
  }, []);

  const loadProducts = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const params = new URLSearchParams();
      params.set('page', String(page));
      params.set('pageSize', String(pageSize));
      params.set('sortBy', sortBy);

      if (search.trim()) params.set('search', search.trim());
      if (categoryId) params.set('categoryId', categoryId);
      for (const bId of selectedBrandIds) {
        params.append('brandIds', String(bId));
      }
      if (minPrice.trim() && !Number.isNaN(Number(minPrice))) {
        params.set('minPrice', minPrice.trim());
      }
      if (maxPrice.trim() && !Number.isNaN(Number(maxPrice))) {
        params.set('maxPrice', maxPrice.trim());
      }
      if (allowStatusFilter) {
        if (statusFilter === 'active') params.set('isActive', 'true');
        if (statusFilter === 'inactive') params.set('isActive', 'false');
      }

      const data = await apiFetch<PagedResult<CatalogProductDto>>(`/api/catalog/products?${params.toString()}`);
      setPageData(data);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Ürünler yüklenemedi.');
    } finally {
      setLoading(false);
    }
  }, [page, pageSize, sortBy, search, categoryId, selectedBrandIds, minPrice, maxPrice, allowStatusFilter, statusFilter]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void loadProducts();
    }, 250);
    return () => window.clearTimeout(timer);
  }, [loadProducts]);

  const toggleBrand = (id: number) => {
    setSelectedBrandIds((prev) =>
      prev.includes(id) ? prev.filter((b) => b !== id) : [...prev, id]
    );
    setPage(1);
  };

  const clearAllFilters = () => {
    setSearch('');
    setSelectedBrandIds([]);
    setCategoryId('');
    setMinPrice('');
    setMaxPrice('');
    setStatusFilter('all');
    setSortBy('newest');
    setPage(1);
  };

  const hasActiveFilters =
    Boolean(search.trim()) ||
    selectedBrandIds.length > 0 ||
    Boolean(categoryId) ||
    Boolean(minPrice.trim()) ||
    Boolean(maxPrice.trim()) ||
    (allowStatusFilter && statusFilter !== 'all');

  const items = pageData?.items ?? [];

  return (
    <div className="space-y-5">
      {/* Gelişmiş Filtre Paneli */}
      <section
        className="space-y-4 border p-4 shadow-xs sm:p-5"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        {/* Üst Arama & Mobil Filtre Aç/Kapa + Masaüstü Select Filtreleri */}
        <div className="grid grid-cols-1 gap-3 md:grid-cols-12">
          <div className="flex gap-2 md:col-span-4">
            <div className="relative flex-1">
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
                placeholder="Örn: Samsung Şarj Soketi USB-C veya kod..."
                className="w-full border py-2 pr-3 pl-9 text-sm outline-none"
                style={{
                  backgroundColor: 'var(--bg-page)',
                  borderColor: 'var(--border-color)',
                  borderRadius: 'var(--radius-btn)'
                }}
              />
            </div>

            <button
              type="button"
              onClick={() => setMobileFiltersOpen((prev) => !prev)}
              className="inline-flex shrink-0 cursor-pointer items-center gap-1.5 border px-3 py-2 text-xs font-semibold md:hidden"
              style={{
                backgroundColor: mobileFiltersOpen || hasActiveFilters ? 'var(--accent-soft)' : 'var(--bg-muted)',
                borderColor: mobileFiltersOpen || hasActiveFilters ? 'var(--accent-primary)' : 'var(--border-color)',
                color: mobileFiltersOpen || hasActiveFilters ? 'var(--accent-primary)' : 'var(--text-primary)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              <SlidersHorizontal className="h-3.5 w-3.5" />
              <span>Filtreler</span>
              {(selectedBrandIds.length + (categoryId ? 1 : 0) + (minPrice ? 1 : 0) + (maxPrice ? 1 : 0)) > 0 && (
                <span
                  className="rounded-full px-1.5 py-0.5 text-[10px] leading-none font-bold"
                  style={{
                    backgroundColor: 'var(--accent-primary)',
                    color: 'var(--accent-text)'
                  }}
                >
                  {selectedBrandIds.length + (categoryId ? 1 : 0) + (minPrice ? 1 : 0) + (maxPrice ? 1 : 0)}
                </span>
              )}
            </button>
          </div>

          <div className={`${mobileFiltersOpen ? 'block' : 'hidden'} md:col-span-3 md:block`}>
            <select
              aria-label="Kategori filtresi"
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
              {filtersMeta?.categories.map((cat) => (
                <option key={cat.id} value={cat.id}>
                  {cat.name} ({cat.productCount})
                </option>
              ))}
            </select>
          </div>

          <div className={`${mobileFiltersOpen ? 'flex' : 'hidden'} gap-2 md:col-span-3 md:flex`}>
            <input
              type="number"
              min={0}
              step="1"
              value={minPrice}
              onChange={(e) => {
                setMinPrice(e.target.value);
                setPage(1);
              }}
              placeholder={
                filtersMeta ? `Min ₺ (${Math.floor(filtersMeta.minCatalogPrice)})` : 'Min ₺'
              }
              className="w-1/2 border px-2.5 py-2 text-sm outline-none"
              style={{
                backgroundColor: 'var(--bg-page)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-btn)'
              }}
            />
            <input
              type="number"
              min={0}
              step="1"
              value={maxPrice}
              onChange={(e) => {
                setMaxPrice(e.target.value);
                setPage(1);
              }}
              placeholder={
                filtersMeta ? `Maks ₺ (${Math.ceil(filtersMeta.maxCatalogPrice)})` : 'Maks ₺'
              }
              className="w-1/2 border px-2.5 py-2 text-sm outline-none"
              style={{
                backgroundColor: 'var(--bg-page)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-btn)'
              }}
            />
          </div>

          <div className={`${mobileFiltersOpen ? 'block' : 'hidden'} md:col-span-2 md:block`}>
            <select
              aria-label="Sıralama"
              value={sortBy}
              onChange={(e) => {
                setSortBy(e.target.value as CatalogSortKey);
                setPage(1);
              }}
              className="w-full border px-2.5 py-2 text-sm outline-none"
              style={{
                backgroundColor: 'var(--bg-page)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              <option value="newest">En Yeni</option>
              <option value="price_asc">Fiyat: Artan</option>
              <option value="price_desc">Fiyat: Azalan</option>
              <option value="name_asc">Ad: A - Z</option>
              <option value="code_asc">Ürün Kodu</option>
            </select>
          </div>
        </div>

        {/* Hızlı Çoklu Telefon Markası Seçici Chipleri (Mobilde Yatay Kaydırmalı) */}
        {filtersMeta && filtersMeta.brands.length > 0 && (
          <div className="b2b-scroll-chips flex flex-nowrap items-center gap-2 overflow-x-auto pb-1 md:flex-wrap md:overflow-visible md:pb-0">
            <span className="shrink-0 text-xs font-semibold" style={{ color: 'var(--text-secondary)' }}>
              Marka:
            </span>
            {filtersMeta.brands.map((brand) => {
              const selected = selectedBrandIds.includes(brand.id);
              return (
                <button
                  key={brand.id}
                  type="button"
                  onClick={() => toggleBrand(brand.id)}
                  className="shrink-0 cursor-pointer border px-3 py-1.5 text-xs font-semibold transition"
                  style={{
                    backgroundColor: selected ? 'var(--accent-primary)' : 'var(--bg-muted)',
                    color: selected ? 'var(--accent-text)' : 'var(--text-primary)',
                    borderColor: selected ? 'var(--accent-primary)' : 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  {brand.name}
                </button>
              );
            })}

            {allowStatusFilter && (
              <select
                aria-label="Aktif Pasif Filtresi"
                value={statusFilter}
                onChange={(e) => {
                  setStatusFilter(e.target.value as 'all' | 'active' | 'inactive');
                  setPage(1);
                }}
                className="ml-auto border px-2.5 py-1 text-xs font-semibold outline-none"
                style={{
                  backgroundColor: 'var(--bg-page)',
                  borderColor: 'var(--border-color)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                <option value="all">Durum: Tümü</option>
                <option value="active">Aktif</option>
                <option value="inactive">Pasif</option>
              </select>
            )}
          </div>
        )}

        {/* Alt Kontrol Çubuğu: Aktif Rozetler + Temizle + Görünüm + Sayfa Boyutu */}
        <div
          className="flex flex-wrap items-center justify-between gap-3 border-t pt-3"
          style={{ borderColor: 'var(--border-color)' }}
        >
          <div className="flex flex-wrap items-center gap-2 text-xs">
            <span style={{ color: 'var(--text-secondary)' }}>
              Toplam <strong>{pageData?.totalCount ?? 0}</strong> ürün bulundu
            </span>

            {search.trim() && (
              <button
                type="button"
                onClick={() => {
                  setSearch('');
                  setPage(1);
                }}
                className="inline-flex cursor-pointer items-center gap-1 px-2 py-0.5 font-semibold"
                style={{
                  backgroundColor: 'var(--accent-soft)',
                  color: 'var(--accent-primary)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                Arama: &quot;{search.trim()}&quot; <X className="h-3 w-3" />
              </button>
            )}

            {hasActiveFilters && (
              <button
                type="button"
                onClick={clearAllFilters}
                className="inline-flex cursor-pointer items-center gap-1 border px-2.5 py-1 font-semibold transition hover:opacity-85"
                style={{
                  backgroundColor: 'var(--bg-muted)',
                  borderColor: 'var(--border-color)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                <FilterX className="h-3.5 w-3.5" />
                Filtreleri Temizle
              </button>
            )}
          </div>

          <div className="flex items-center gap-2">
            <select
              aria-label="Sayfa başına gösterilecek ürün sayısı"
              value={pageSize}
              onChange={(e) => {
                setPageSize(Number(e.target.value) as 20 | 50 | 100);
                setPage(1);
              }}
              className="border px-2.5 py-1.5 text-xs font-semibold outline-none"
              style={{
                backgroundColor: 'var(--bg-page)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              <option value={20}>20 ürün</option>
              <option value={50}>50 ürün</option>
              <option value={100}>100 ürün</option>
            </select>

            <div
              className="inline-flex border p-0.5"
              style={{
                backgroundColor: 'var(--bg-page)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              <button
                type="button"
                aria-label="Kart görünümü"
                onClick={() => setViewMode('grid')}
                className="inline-flex cursor-pointer items-center gap-1 px-2.5 py-1 text-xs font-semibold"
                style={{
                  backgroundColor: viewMode === 'grid' ? 'var(--accent-primary)' : 'transparent',
                  color: viewMode === 'grid' ? 'var(--accent-text)' : 'var(--text-secondary)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                <LayoutGrid className="h-3.5 w-3.5" />
                <span className="hidden sm:inline">Kart</span>
              </button>
              <button
                type="button"
                aria-label="Tablo görünümü"
                onClick={() => setViewMode('table')}
                className="inline-flex cursor-pointer items-center gap-1 px-2.5 py-1 text-xs font-semibold"
                style={{
                  backgroundColor: viewMode === 'table' ? 'var(--accent-primary)' : 'transparent',
                  color: viewMode === 'table' ? 'var(--accent-text)' : 'var(--text-secondary)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                <List className="h-3.5 w-3.5" />
                <span className="hidden sm:inline">Tablo</span>
              </button>
            </div>
          </div>
        </div>
      </section>

      {error && (
        <div
          className="flex items-center gap-2 border border-red-300 bg-red-50 px-4 py-3 text-sm text-red-700"
          style={{ borderRadius: 'var(--radius-btn)' }}
        >
          <AlertCircle className="h-4 w-4 shrink-0" />
          <span>{error}</span>
        </div>
      )}

      {/* Ürün Listesi */}
      {loading && items.length === 0 ? (
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
          {Array.from({ length: 8 }).map((_, idx) => (
            <div
              key={idx}
              className="h-72 animate-pulse border"
              style={{
                backgroundColor: 'var(--bg-surface)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-card)'
              }}
            />
          ))}
        </div>
      ) : items.length === 0 ? (
        <div
          className="border p-10 text-center"
          style={{
            backgroundColor: 'var(--bg-surface)',
            borderColor: 'var(--border-color)',
            borderRadius: 'var(--radius-card)'
          }}
        >
          <Package className="mx-auto h-10 w-10" style={{ color: 'var(--text-secondary)' }} />
          <p className="mt-3 font-semibold">Arama kriterlerinize uygun ürün bulunamadı</p>
          <p className="mt-1 text-xs" style={{ color: 'var(--text-secondary)' }}>
            Farklı anahtar kelimeler deneyebilir veya filtreleri sıfırlayabilirsiniz.
          </p>
          {hasActiveFilters && (
            <button
              type="button"
              onClick={clearAllFilters}
              className="mt-4 cursor-pointer px-4 py-2 text-xs font-semibold"
              style={{
                backgroundColor: 'var(--accent-primary)',
                color: 'var(--accent-text)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              Tüm Filtreleri Temizle
            </button>
          )}
        </div>
      ) : viewMode === 'grid' ? (
        <section className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
          {items.map((product) => (
            <article
              key={product.id}
              className="flex flex-col justify-between overflow-hidden border shadow-xs transition hover:shadow-md"
              style={{
                backgroundColor: 'var(--bg-surface)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-card)'
              }}
            >
              <div>
                <div
                  onClick={() => setDetailProduct(product)}
                  className="relative flex h-44 cursor-pointer items-center justify-center overflow-hidden border-b"
                  style={{
                    backgroundColor: 'var(--bg-muted)',
                    borderColor: 'var(--border-color)'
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
                    <Package className="h-12 w-12" style={{ color: 'var(--text-secondary)' }} />
                  )}
                  <span
                    className="absolute top-2.5 left-2.5 px-2 py-0.5 font-mono text-[11px] font-bold"
                    style={{
                      backgroundColor: 'var(--bg-surface)',
                      color: 'var(--accent-primary)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  >
                    {product.code}
                  </span>
                </div>

                <div className="space-y-2 p-4">
                  <p className="text-[11px] font-medium" style={{ color: 'var(--text-secondary)' }}>
                    {product.categoryName}
                  </p>
                  <h3
                    onClick={() => setDetailProduct(product)}
                    className="line-clamp-2 cursor-pointer text-sm font-bold leading-snug hover:underline"
                  >
                    {product.name}
                  </h3>
                  <div className="flex flex-wrap gap-1 pt-0.5">
                    {product.brands.slice(0, 4).map((b) => (
                      <span
                        key={b.id}
                        className="px-2 py-0.5 text-[10px] font-semibold"
                        style={{
                          backgroundColor: 'var(--accent-soft)',
                          color: 'var(--accent-primary)',
                          borderRadius: 'var(--radius-btn)'
                        }}
                      >
                        {b.name}
                      </span>
                    ))}
                    {product.brands.length > 4 && (
                      <span
                        className="px-2 py-0.5 text-[10px] font-semibold"
                        style={{
                          backgroundColor: 'var(--bg-muted)',
                          color: 'var(--text-secondary)',
                          borderRadius: 'var(--radius-btn)'
                        }}
                      >
                        +{product.brands.length - 4}
                      </span>
                    )}
                  </div>
                </div>
              </div>

              <div
                className="flex items-center justify-between gap-2 border-t px-4 py-3"
                style={{ borderColor: 'var(--border-color)' }}
              >
                <span className="text-base font-extrabold" style={{ color: 'var(--accent-primary)' }}>
                  {formatCurrencyTRY(product.price)}
                </span>
                <div className="flex items-center gap-1.5">
                  <button
                    type="button"
                    aria-label={`${product.name} detay`}
                    onClick={() => setDetailProduct(product)}
                    className="cursor-pointer border p-2 transition hover:opacity-85"
                    style={{
                      backgroundColor: 'var(--bg-muted)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-btn)'
                    }}
                  >
                    <Eye className="h-4 w-4" />
                  </button>
                  {onAddToCart && (
                    <button
                      type="button"
                      onClick={() => onAddToCart(product, 1)}
                      className="inline-flex cursor-pointer items-center gap-1.5 px-3 py-2 text-xs font-semibold transition hover:opacity-90"
                      style={{
                        backgroundColor: 'var(--accent-primary)',
                        color: 'var(--accent-text)',
                        borderRadius: 'var(--radius-btn)'
                      }}
                    >
                      <ShoppingCart className="h-3.5 w-3.5" />
                      Sepete Ekle
                    </button>
                  )}
                </div>
              </div>
            </article>
          ))}
        </section>
      ) : (
        <section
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
                  <th className="px-5 py-3">Ürün</th>
                  <th className="px-4 py-3">Kategori</th>
                  <th className="px-4 py-3">Uyumlu Markalar</th>
                  <th className="px-4 py-3 text-right">Fiyat</th>
                  <th className="px-5 py-3 text-right">İşlem</th>
                </tr>
              </thead>
              <tbody>
                {items.map((product) => (
                  <tr
                    key={product.id}
                    className="border-b last:border-b-0"
                    style={{ borderColor: 'var(--border-color)' }}
                  >
                    <td className="px-5 py-3">
                      <div className="flex items-center gap-3">
                        <div
                          className="flex h-11 w-11 shrink-0 items-center justify-center overflow-hidden border"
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
                          <p
                            onClick={() => setDetailProduct(product)}
                            className="cursor-pointer font-semibold hover:underline"
                          >
                            {product.name}
                          </p>
                          <p className="font-mono text-xs" style={{ color: 'var(--accent-primary)' }}>
                            {product.code}
                          </p>
                        </div>
                      </div>
                    </td>
                    <td className="px-4 py-3 text-xs" style={{ color: 'var(--text-secondary)' }}>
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
                    <td className="px-4 py-3 text-right font-bold" style={{ color: 'var(--accent-primary)' }}>
                      {formatCurrencyTRY(product.price)}
                    </td>
                    <td className="px-5 py-3 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={() => setDetailProduct(product)}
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
                        {onAddToCart && (
                          <button
                            type="button"
                            onClick={() => onAddToCart(product, 1)}
                            className="inline-flex cursor-pointer items-center gap-1 px-3 py-1.5 text-xs font-semibold"
                            style={{
                              backgroundColor: 'var(--accent-primary)',
                              color: 'var(--accent-text)',
                              borderRadius: 'var(--radius-btn)'
                            }}
                          >
                            <ShoppingCart className="h-3.5 w-3.5" />
                            Sepete Ekle
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}

      {/* Sayfalama Alt Çubuğu */}
      {pageData && (
        <div
          className="flex flex-wrap items-center justify-between gap-3 border px-5 py-3 text-xs"
          style={{
            backgroundColor: 'var(--bg-surface)',
            borderColor: 'var(--border-color)',
            borderRadius: 'var(--radius-card)',
            color: 'var(--text-secondary)'
          }}
        >
          <span>
            Toplam <strong>{pageData.totalCount}</strong> kayıt • Sayfa{' '}
            <strong>{pageData.page}</strong> / <strong>{Math.max(1, pageData.totalPages)}</strong>
          </span>

          <div className="flex items-center gap-1.5">
            <button
              type="button"
              disabled={pageData.page <= 1}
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

            {Array.from({ length: Math.max(1, pageData.totalPages) }, (_, idx) => idx + 1)
              .slice(Math.max(0, pageData.page - 3), pageData.page + 2)
              .map((pageNum) => (
                <button
                  key={pageNum}
                  type="button"
                  onClick={() => setPage(pageNum)}
                  className="cursor-pointer border px-2.5 py-1 font-semibold"
                  style={{
                    backgroundColor:
                      pageNum === pageData.page ? 'var(--accent-primary)' : 'var(--bg-muted)',
                    color: pageNum === pageData.page ? 'var(--accent-text)' : 'var(--text-primary)',
                    borderColor:
                      pageNum === pageData.page ? 'var(--accent-primary)' : 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  {pageNum}
                </button>
              ))}

            <button
              type="button"
              disabled={pageData.page >= pageData.totalPages}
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

      <ProductDetailModal
        product={detailProduct}
        onClose={() => setDetailProduct(null)}
        onAddToCart={onAddToCart}
      />
    </div>
  );
}
