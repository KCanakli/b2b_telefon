import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowRight,
  Minus,
  Package,
  Plus,
  ShoppingCart,
  Trash2
} from 'lucide-react';
import { useCart } from '../../contexts/CartContext';
import { apiFetch, ApiError } from '../../services/apiClient';
import type { OrderDetailDto } from '../../types/orders';
import { formatCurrencyTRY } from '../../utils/formatters';

export function DealerCartPage() {
  const { cart, loading, refreshCart, updateQuantity, removeItem, clearCart } = useCart();
  const navigate = useNavigate();

  const [busyProductId, setBusyProductId] = useState<string | null>(null);
  const [clearing, setClearing] = useState(false);
  const [submittingOrder, setSubmittingOrder] = useState(false);
  const [dealerNote, setDealerNote] = useState('');
  const [error, setError] = useState<string | null>(null);

  const handleQtyChange = async (productId: string, nextQty: number) => {
    setBusyProductId(productId);
    setError(null);
    try {
      await updateQuantity(productId, Math.max(0, Math.min(9999, nextQty)));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Miktar güncellenemedi.');
    } finally {
      setBusyProductId(null);
    }
  };

  const handleRemove = async (productId: string) => {
    setBusyProductId(productId);
    setError(null);
    try {
      await removeItem(productId);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Ürün sepetten çıkarılamadı.');
    } finally {
      setBusyProductId(null);
    }
  };

  const handleClear = async () => {
    setClearing(true);
    setError(null);
    try {
      await clearCart();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Sepet temizlenemedi.');
    } finally {
      setClearing(false);
    }
  };

  const handleConfirmOrder = async () => {
    if (cart.hasUnavailableItems || cart.items.length === 0) return;

    setSubmittingOrder(true);
    setError(null);
    try {
      const createdOrder = await apiFetch<OrderDetailDto>('/api/dealer/orders', {
        method: 'POST',
        body: JSON.stringify({
          dealerNote: dealerNote.trim() || undefined
        })
      });
      await refreshCart();
      navigate('/dealer/orders', {
        replace: true,
        state: { createdOrderNumber: createdOrder.orderNumber, createdOrderId: createdOrder.id }
      });
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Sipariş oluşturulamadı.');
    } finally {
      setSubmittingOrder(false);
    }
  };

  if (loading && cart.items.length === 0) {
    return (
      <div
        className="h-48 animate-pulse border p-6"
        style={{
          backgroundColor: 'var(--bg-surface)',
          borderColor: 'var(--border-color)',
          borderRadius: 'var(--radius-card)'
        }}
      />
    );
  }

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-lg font-bold sm:text-xl">Sepetim</h2>
          <p className="text-xs sm:text-sm" style={{ color: 'var(--text-secondary)' }}>
            Tüm birim fiyatlar ve genel toplam sunucu tarafında güncel ürün fiyatlarından hesaplanır.
          </p>
        </div>

        <div className="flex items-center gap-2">
          <Link
            to="/dealer/products"
            className="inline-flex items-center gap-1.5 border px-3.5 py-2 text-xs font-semibold"
            style={{
              backgroundColor: 'var(--bg-surface)',
              borderColor: 'var(--border-color)',
              borderRadius: 'var(--radius-btn)'
            }}
          >
            Alışverişe Devam Et
          </Link>

          {cart.items.length > 0 && (
            <button
              type="button"
              disabled={clearing}
              onClick={() => void handleClear()}
              className="inline-flex cursor-pointer items-center gap-1.5 border px-3.5 py-2 text-xs font-semibold text-red-600 disabled:opacity-50"
              style={{
                backgroundColor: 'var(--bg-surface)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-btn)'
              }}
            >
              <Trash2 className="h-3.5 w-3.5" />
              {clearing ? 'Temizleniyor...' : 'Sepeti Temizle'}
            </button>
          )}
        </div>
      </div>

      {error && (
        <div
          className="border border-red-300 bg-red-50 px-4 py-3 text-sm text-red-700"
          style={{ borderRadius: 'var(--radius-btn)' }}
        >
          {error}
        </div>
      )}

      {cart.hasUnavailableItems && (
        <div
          className="flex items-start gap-2.5 border border-amber-400 bg-amber-50 px-4 py-3 text-xs font-semibold text-amber-900"
          style={{ borderRadius: 'var(--radius-btn)' }}
        >
          <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" />
          <span>
            Sepetinizde satıştan kaldırılmış (pasif) ürünler bulunuyor. Sipariş öncesinde lütfen bu ürünleri sepetten çıkarın.
          </span>
        </div>
      )}

      {cart.items.length === 0 ? (
        <section
          className="border p-10 text-center shadow-xs"
          style={{
            backgroundColor: 'var(--bg-surface)',
            borderColor: 'var(--border-color)',
            borderRadius: 'var(--radius-card)'
          }}
        >
          <ShoppingCart className="mx-auto h-12 w-12" style={{ color: 'var(--text-secondary)' }} />
          <h3 className="mt-3 text-base font-bold">Sepetiniz şu anda boş</h3>
          <p className="mt-1 text-sm" style={{ color: 'var(--text-secondary)' }}>
            Ürün kataloğundan telefon markasına göre parça veya aksesuar ekleyebilirsiniz.
          </p>
          <Link
            to="/dealer/products"
            className="mt-5 inline-flex items-center gap-2 px-5 py-2.5 text-xs font-semibold"
            style={{
              backgroundColor: 'var(--accent-primary)',
              color: 'var(--accent-text)',
              borderRadius: 'var(--radius-btn)'
            }}
          >
            Ürün Kataloğuna Git
            <ArrowRight className="h-4 w-4" />
          </Link>
        </section>
      ) : (
        <div className="grid grid-cols-1 gap-5 lg:grid-cols-12">
          {/* Sepet Kalemleri (Mobilde Kartlar, Tablet/Masaüstünde Tablo) */}
          <div className="space-y-3 lg:col-span-8">
            {/* Mobil Kart Görünümü */}
            <div className="space-y-3 md:hidden">
              {cart.items.map((item) => {
                const busy = busyProductId === item.productId;
                return (
                  <div
                    key={item.productId}
                    className="space-y-3 border p-4 shadow-xs"
                    style={{
                      backgroundColor: 'var(--bg-surface)',
                      borderColor: 'var(--border-color)',
                      borderRadius: 'var(--radius-card)',
                      opacity: item.isProductActive ? 1 : 0.72
                    }}
                  >
                    <div className="flex items-start gap-3">
                      <div
                        className="flex h-14 w-14 shrink-0 items-center justify-center overflow-hidden border"
                        style={{
                          backgroundColor: 'var(--bg-muted)',
                          borderColor: 'var(--border-color)',
                          borderRadius: 'var(--radius-btn)'
                        }}
                      >
                        {item.primaryImageUrl ? (
                          <img
                            src={item.primaryImageUrl}
                            alt={item.productName}
                            loading="lazy"
                            decoding="async"
                            className="h-full w-full object-cover"
                          />
                        ) : (
                          <Package className="h-5 w-5" style={{ color: 'var(--text-secondary)' }} />
                        )}
                      </div>

                      <div className="min-w-0 flex-1">
                        <p className="text-sm font-semibold leading-snug">{item.productName}</p>
                        <p className="font-mono text-xs" style={{ color: 'var(--accent-primary)' }}>
                          {item.productCode}
                        </p>
                        <p className="mt-1 text-xs" style={{ color: 'var(--text-secondary)' }}>
                          Birim: {formatCurrencyTRY(item.unitPrice)}
                        </p>
                      </div>

                      <button
                        type="button"
                        aria-label={`${item.productName} sepetten çıkar`}
                        disabled={busy}
                        onClick={() => void handleRemove(item.productId)}
                        className="cursor-pointer border p-2 text-red-600"
                        style={{
                          backgroundColor: 'var(--bg-muted)',
                          borderColor: 'var(--border-color)',
                          borderRadius: 'var(--radius-btn)'
                        }}
                      >
                        <Trash2 className="h-4 w-4" />
                      </button>
                    </div>

                    <div
                      className="flex items-center justify-between border-t pt-3"
                      style={{ borderColor: 'var(--border-color)' }}
                    >
                      <div
                        className="flex items-center border"
                        style={{ borderColor: 'var(--border-color)', borderRadius: 'var(--radius-btn)' }}
                      >
                        <button
                          type="button"
                          aria-label="Miktarı azalt"
                          disabled={busy}
                          onClick={() => void handleQtyChange(item.productId, item.quantity - 1)}
                          className="cursor-pointer p-2.5 disabled:opacity-40"
                        >
                          <Minus className="h-4 w-4" />
                        </button>
                        <span className="min-w-10 text-center text-sm font-bold">{item.quantity}</span>
                        <button
                          type="button"
                          aria-label="Miktarı artır"
                          disabled={busy || !item.isProductActive}
                          onClick={() => void handleQtyChange(item.productId, item.quantity + 1)}
                          className="cursor-pointer p-2.5 disabled:opacity-40"
                        >
                          <Plus className="h-4 w-4" />
                        </button>
                      </div>

                      <span className="text-base font-extrabold" style={{ color: 'var(--accent-primary)' }}>
                        {formatCurrencyTRY(item.lineTotal)}
                      </span>
                    </div>
                  </div>
                );
              })}
            </div>

            {/* Tablet / Masaüstü Tablo Görünümü */}
            <section
              className="hidden overflow-hidden border shadow-xs md:block"
              style={{
                backgroundColor: 'var(--bg-surface)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-card)'
              }}
            >
              <div className="overflow-x-auto">
                <table className="w-full min-w-[680px] text-left text-sm">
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
                    <th className="px-4 py-3 text-right">Birim Fiyat</th>
                    <th className="px-4 py-3 text-center">Miktar</th>
                    <th className="px-4 py-3 text-right">Satır Toplamı</th>
                    <th className="px-5 py-3 text-right">Sil</th>
                  </tr>
                </thead>
                <tbody>
                  {cart.items.map((item) => {
                    const busy = busyProductId === item.productId;
                    return (
                      <tr
                        key={item.productId}
                        className="border-b last:border-b-0"
                        style={{
                          borderColor: 'var(--border-color)',
                          opacity: item.isProductActive ? 1 : 0.72
                        }}
                      >
                        <td className="px-5 py-3.5">
                          <div className="flex items-center gap-3">
                            <div
                              className="flex h-12 w-12 shrink-0 items-center justify-center overflow-hidden border"
                              style={{
                                backgroundColor: 'var(--bg-muted)',
                                borderColor: 'var(--border-color)',
                                borderRadius: 'var(--radius-btn)'
                              }}
                            >
                              {item.primaryImageUrl ? (
                                <img
                                  src={item.primaryImageUrl}
                                  alt={item.productName}
                                  loading="lazy"
                                  decoding="async"
                                  className="h-full w-full object-cover"
                                />
                              ) : (
                                <Package className="h-5 w-5" style={{ color: 'var(--text-secondary)' }} />
                              )}
                            </div>
                            <div>
                              <p className="font-semibold">{item.productName}</p>
                              <div className="flex items-center gap-2">
                                <span className="font-mono text-xs" style={{ color: 'var(--accent-primary)' }}>
                                  {item.productCode}
                                </span>
                                {!item.isProductActive && (
                                  <span className="text-[11px] font-bold text-red-600">
                                    (Satışa Kapalı)
                                  </span>
                                )}
                              </div>
                            </div>
                          </div>
                        </td>
                        <td className="px-4 py-3.5 text-right text-xs font-semibold">
                          {formatCurrencyTRY(item.unitPrice)}
                        </td>
                        <td className="px-4 py-3.5">
                          <div
                            className="mx-auto flex w-fit items-center border"
                            style={{ borderColor: 'var(--border-color)', borderRadius: 'var(--radius-btn)' }}
                          >
                            <button
                              type="button"
                              aria-label="Miktarı azalt"
                              disabled={busy}
                              onClick={() => void handleQtyChange(item.productId, item.quantity - 1)}
                              className="cursor-pointer p-1.5 hover:opacity-75 disabled:opacity-40"
                            >
                              <Minus className="h-3.5 w-3.5" />
                            </button>
                            <input
                              type="number"
                              min={1}
                              max={9999}
                              aria-label={`${item.productName} miktar`}
                              value={item.quantity}
                              disabled={busy}
                              onChange={(e) => {
                                const val = Number(e.target.value);
                                if (!Number.isNaN(val) && val >= 1) {
                                  void handleQtyChange(item.productId, val);
                                }
                              }}
                              className="w-14 bg-transparent text-center text-xs font-bold outline-none"
                            />
                            <button
                              type="button"
                              aria-label="Miktarı artır"
                              disabled={busy || !item.isProductActive}
                              onClick={() => void handleQtyChange(item.productId, item.quantity + 1)}
                              className="cursor-pointer p-1.5 hover:opacity-75 disabled:opacity-40"
                            >
                              <Plus className="h-3.5 w-3.5" />
                            </button>
                          </div>
                        </td>
                        <td className="px-4 py-3.5 text-right font-bold" style={{ color: 'var(--accent-primary)' }}>
                          {formatCurrencyTRY(item.lineTotal)}
                        </td>
                        <td className="px-5 py-3.5 text-right">
                          <button
                            type="button"
                            aria-label={`${item.productName} sepetten çıkar`}
                            disabled={busy}
                            onClick={() => void handleRemove(item.productId)}
                            className="cursor-pointer border p-1.5 text-red-600 transition hover:opacity-80 disabled:opacity-40"
                            style={{
                              backgroundColor: 'var(--bg-muted)',
                              borderColor: 'var(--border-color)',
                              borderRadius: 'var(--radius-btn)'
                            }}
                          >
                            <Trash2 className="h-4 w-4" />
                          </button>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </section>
          </div>

          {/* Sağ Özet ve Sipariş Onay Kartı */}
          <aside className="lg:col-span-4">
            <div
              className="sticky top-24 space-y-4 border p-5 shadow-xs"
              style={{
                backgroundColor: 'var(--bg-surface)',
                borderColor: 'var(--border-color)',
                borderRadius: 'var(--radius-card)'
              }}
            >
              <h3 className="text-base font-bold">Sipariş Özeti</h3>

              <div className="space-y-2 border-y py-3 text-sm" style={{ borderColor: 'var(--border-color)' }}>
                <div className="flex justify-between">
                  <span style={{ color: 'var(--text-secondary)' }}>Ürün Çeşidi</span>
                  <span className="font-semibold">{cart.distinctProductCount} kalem</span>
                </div>
                <div className="flex justify-between">
                  <span style={{ color: 'var(--text-secondary)' }}>Toplam Adet</span>
                  <span className="font-semibold">{cart.totalItemCount} adet</span>
                </div>
              </div>

              <div className="flex items-baseline justify-between">
                <span className="text-sm font-semibold">Genel Toplam</span>
                <span className="text-2xl font-extrabold" style={{ color: 'var(--accent-primary)' }}>
                  {formatCurrencyTRY(cart.totalAmount)}
                </span>
              </div>

              <div>
                <label htmlFor="dealer-order-note" className="mb-1 block text-xs font-semibold">
                  Sipariş Notu (Opsiyonel)
                </label>
                <textarea
                  id="dealer-order-note"
                  rows={2}
                  maxLength={500}
                  value={dealerNote}
                  onChange={(e) => setDealerNote(e.target.value)}
                  placeholder="Sevkiyat veya paketleme notunuz..."
                  className="w-full border px-3 py-2 text-xs outline-none"
                  style={{
                    backgroundColor: 'var(--bg-page)',
                    borderColor: 'var(--border-color)',
                    borderRadius: 'var(--radius-btn)'
                  }}
                />
              </div>

              <button
                type="button"
                disabled={submittingOrder || cart.hasUnavailableItems || cart.items.length === 0}
                onClick={() => void handleConfirmOrder()}
                className="flex w-full cursor-pointer items-center justify-center gap-2 px-4 py-2.5 text-sm font-semibold shadow-xs transition hover:opacity-90 disabled:cursor-not-allowed disabled:opacity-50"
                style={{
                  backgroundColor: 'var(--accent-primary)',
                  color: 'var(--accent-text)',
                  borderRadius: 'var(--radius-btn)'
                }}
              >
                <span>{submittingOrder ? 'Sipariş Oluşturuluyor...' : 'Siparişi Onayla'}</span>
                <ArrowRight className="h-4 w-4" />
              </button>
            </div>
          </aside>
        </div>
      )}
    </div>
  );
}
