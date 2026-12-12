import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { AlertCircle, CheckCircle2, ShoppingCart } from 'lucide-react';
import { CatalogBrowser } from '../../components/catalog/CatalogBrowser';
import { useCart } from '../../contexts/CartContext';
import { ApiError } from '../../services/apiClient';
import type { CatalogProductDto } from '../../types/browse';

export function DealerCatalogPage() {
  const { addToCart } = useCart();
  const [notice, setNotice] = useState<{ type: 'success' | 'error'; text: string } | null>(null);

  useEffect(() => {
    if (!notice) return;
    const timer = window.setTimeout(() => setNotice(null), 4000);
    return () => window.clearTimeout(timer);
  }, [notice]);

  const handleAddToCart = async (product: CatalogProductDto, quantity: number) => {
    try {
      const updated = await addToCart(product.id, quantity);
      setNotice({
        type: 'success',
        text: `"${product.name}" (${quantity} adet) sepete eklendi. Sepette toplam ${updated.totalItemCount} ürün var.`
      });
    } catch (err) {
      setNotice({
        type: 'error',
        text: err instanceof ApiError ? err.message : 'Ürün sepete eklenemedi.'
      });
    }
  };

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-lg font-bold sm:text-xl">B2B Ürün Kataloğu</h2>
          <p className="text-xs sm:text-sm" style={{ color: 'var(--text-secondary)' }}>
            Telefon markası, ürün kodu, kategori, özellik ve fiyat aralığına göre anlık filtreleme yapın.
          </p>
        </div>

        <Link
          to="/dealer/cart"
          className="inline-flex items-center gap-2 border px-3.5 py-2 text-xs font-semibold transition hover:opacity-85"
          style={{
            backgroundColor: 'var(--bg-surface)',
            borderColor: 'var(--border-color)',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <ShoppingCart className="h-4 w-4" style={{ color: 'var(--accent-primary)' }} />
          Sepete Git
        </Link>
      </div>

      {notice && (
        <div
          role="status"
          className="flex flex-wrap items-center justify-between gap-2 border px-4 py-3 text-xs font-semibold shadow-xs"
          style={{
            backgroundColor: notice.type === 'success' ? 'var(--accent-soft)' : 'rgba(220, 38, 38, 0.12)',
            borderColor: notice.type === 'success' ? 'var(--accent-primary)' : '#dc2626',
            color: notice.type === 'success' ? 'var(--accent-primary)' : '#dc2626',
            borderRadius: 'var(--radius-btn)'
          }}
        >
          <div className="flex items-center gap-2">
            {notice.type === 'success' ? (
              <CheckCircle2 className="h-4 w-4 shrink-0" />
            ) : (
              <AlertCircle className="h-4 w-4 shrink-0" />
            )}
            <span>{notice.text}</span>
          </div>

          {notice.type === 'success' && (
            <Link
              to="/dealer/cart"
              className="px-3 py-1 text-xs font-bold underline"
              style={{ color: 'var(--accent-primary)' }}
            >
              Sepeti Görüntüle
            </Link>
          )}
        </div>
      )}

      <CatalogBrowser
        onAddToCart={(product, qty) => {
          void handleAddToCart(product, qty);
        }}
      />
    </div>
  );
}
