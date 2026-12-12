import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import { useAuth } from './AuthContext';
import { apiFetch } from '../services/apiClient';
import type { CartDto } from '../types/cart';

interface CartContextValue {
  cart: CartDto;
  loading: boolean;
  refreshCart: () => Promise<void>;
  addToCart: (productId: string, quantity?: number) => Promise<CartDto>;
  updateQuantity: (productId: string, quantity: number) => Promise<CartDto>;
  removeItem: (productId: string) => Promise<CartDto>;
  clearCart: () => Promise<CartDto>;
}

const EMPTY_CART: CartDto = {
  cartId: null,
  items: [],
  totalItemCount: 0,
  distinctProductCount: 0,
  totalAmount: 0,
  hasUnavailableItems: false,
  updatedAt: new Date(0).toISOString()
};

const CartContext = createContext<CartContextValue | null>(null);

export function CartProvider({ children }: { children: ReactNode }) {
  const { user } = useAuth();
  const [cart, setCart] = useState<CartDto>(EMPTY_CART);
  const [loading, setLoading] = useState<boolean>(false);

  const refreshCart = useCallback(async () => {
    if (!user || user.role !== 'Dealer') {
      setCart(EMPTY_CART);
      return;
    }

    setLoading(true);
    try {
      const data = await apiFetch<CartDto>('/api/dealer/cart');
      setCart(data);
    } finally {
      setLoading(false);
    }
  }, [user]);

  useEffect(() => {
    if (user?.role === 'Dealer') {
      void refreshCart();
    } else {
      setCart(EMPTY_CART);
    }
  }, [user, refreshCart]);

  const addToCart = useCallback(async (productId: string, quantity = 1) => {
    const updated = await apiFetch<CartDto>('/api/dealer/cart/items', {
      method: 'POST',
      body: JSON.stringify({ productId, quantity })
    });
    setCart(updated);
    return updated;
  }, []);

  const updateQuantity = useCallback(async (productId: string, quantity: number) => {
    const updated = await apiFetch<CartDto>(`/api/dealer/cart/items/${productId}`, {
      method: 'PUT',
      body: JSON.stringify({ quantity })
    });
    setCart(updated);
    return updated;
  }, []);

  const removeItem = useCallback(async (productId: string) => {
    const updated = await apiFetch<CartDto>(`/api/dealer/cart/items/${productId}`, {
      method: 'DELETE'
    });
    setCart(updated);
    return updated;
  }, []);

  const clearCart = useCallback(async () => {
    const updated = await apiFetch<CartDto>('/api/dealer/cart', {
      method: 'DELETE'
    });
    setCart(updated);
    return updated;
  }, []);

  return (
    <CartContext.Provider
      value={{
        cart,
        loading,
        refreshCart,
        addToCart,
        updateQuantity,
        removeItem,
        clearCart
      }}
    >
      {children}
    </CartContext.Provider>
  );
}

export function useCart(): CartContextValue {
  const ctx = useContext(CartContext);
  if (!ctx) {
    throw new Error('useCart yalnızca CartProvider içinde kullanılabilir.');
  }
  return ctx;
}
