export interface CartItemDto {
  productId: string;
  productCode: string;
  productName: string;
  primaryImageUrl: string | null;
  unitPrice: number;
  quantity: number;
  lineTotal: number;
  isProductActive: boolean;
}

export interface CartDto {
  cartId: string | null;
  items: CartItemDto[];
  totalItemCount: number;
  distinctProductCount: number;
  totalAmount: number;
  hasUnavailableItems: boolean;
  updatedAt: string;
}
