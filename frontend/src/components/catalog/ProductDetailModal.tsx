import { useState } from 'react';
import { Package, ShoppingCart, Smartphone, X } from 'lucide-react';
import type { CatalogProductDto } from '../../types/browse';
import { formatCurrencyTRY } from '../../utils/formatters';

interface ProductDetailModalProps {
  product: CatalogProductDto | null;
  onClose: () => void;
  onAddToCart?: (product: CatalogProductDto, quantity: number) => void;
}

export function ProductDetailModal({ product, onClose, onAddToCart }: ProductDetailModalProps) {
  const [quantity, setQuantity] = useState(1);

  if (!product) return null;

  const specItems = (product.specifications ?? '')
    .split(/[\n,]+/)
    .map((s) => s.trim())
    .filter(Boolean);

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/55 p-4" onClick={onClose}>
      <div
        className="max-h-[92vh] w-full max-w-2xl overflow-y-auto border p-6 shadow-xl"
        onClick={(e) => e.stopPropagation()}
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      >
        <div className="mb-4 flex items-start justify-between gap-3">
          <div>
            <span
              className="inline-block px-2.5 py-0.5 font-mono text-xs font-semibold"
              style={{
                backgroundColor: 'var(--accent-soft)',
                color: 'var(--accent-primary)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              {product.code}
            </span>
            <h2 className="mt-1.5 text-lg font-bold sm:text-xl">{product.name}</h2>
            <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
              Kategori: {product.categoryName}
            </p>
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

        <div className="grid grid-cols-1 gap-5 sm:grid-cols-12">
          <div
            className="flex aspect-square items-center justify-center overflow-hidden border sm:col-span-5"
            style={{
              backgroundColor: 'var(--bg-muted)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-card)'
            }}
          >
            {product.primaryImageUrl ? (
              <img
                src={product.primaryImageUrl}
                alt={product.name}
                className="h-full w-full object-cover"
              />
            ) : (
              <Package className="h-14 w-14" style={{ color: 'var(--text-secondary)' }} />
            )}
          </div>

          <div className="flex flex-col justify-between space-y-4 sm:col-span-7">
            <div className="space-y-3">
              <div>
                <p className="text-xs" style={{ color: 'var(--text-secondary)' }}>
                  Bayi Birim Fiyatı
                </p>
                <p className="text-2xl font-extrabold" style={{ color: 'var(--accent-primary)' }}>
                  {formatCurrencyTRY(product.price)}
                </p>
              </div>

              <div>
                <p className="mb-1.5 flex items-center gap-1 text-xs font-semibold">
                  <Smartphone className="h-3.5 w-3.5" style={{ color: 'var(--accent-primary)' }} />
                  Uyumlu Telefon Markaları
                </p>
                <div className="flex flex-wrap gap-1.5">
                  {product.brands.map((b) => (
                    <span
                      key={b.id}
                      className="px-2.5 py-0.5 text-xs font-semibold"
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
              </div>

              {product.description && (
                <div>
                  <p className="text-xs font-semibold">Açıklama</p>
                  <p className="mt-0.5 text-sm leading-relaxed" style={{ color: 'var(--text-secondary)' }}>
                    {product.description}
                  </p>
                </div>
              )}

              {specItems.length > 0 && (
                <div>
                  <p className="mb-1 text-xs font-semibold">Teknik Özellikler</p>
                  <ul className="space-y-1 text-xs" style={{ color: 'var(--text-secondary)' }}>
                    {specItems.map((spec, idx) => (
                      <li key={idx} className="flex items-start gap-1.5">
                        <span style={{ color: 'var(--accent-primary)' }}>•</span>
                        <span>{spec}</span>
                      </li>
                    ))}
                  </ul>
                </div>
              )}
            </div>

            {onAddToCart && (
              <div
                className="flex flex-wrap items-center gap-2 border-t pt-4"
                style={{ borderColor: 'var(--border-color)' }}
              >
                <input
                  type="number"
                  min={1}
                  max={999}
                  aria-label="Sipariş miktarı"
                  value={quantity}
                  onChange={(e) => setQuantity(Math.min(999, Math.max(1, Number(e.target.value) || 1)))}
                  className="w-20 border px-3 py-2 text-center text-sm font-semibold outline-none"
                  style={{
                    backgroundColor: 'var(--bg-page)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                />
                <button
                  type="button"
                  onClick={() => {
                    onAddToCart(product, quantity);
                    onClose();
                  }}
                  className="inline-flex flex-1 cursor-pointer items-center justify-center gap-2 px-4 py-2 text-xs font-semibold transition hover:opacity-90"
                  style={{
                    backgroundColor: 'var(--accent-primary)',
                    color: 'var(--accent-text)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                >
                  <ShoppingCart className="h-4 w-4" />
                  Sepete Ekle
                </button>
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
