export interface OrderItemDto {
  id: string;
  productId: string;
  productCode: string;
  productName: string;
  unitPrice: number;
  quantity: number;
  lineTotal: number;
}

export interface OrderStatusHistoryDto {
  id: string;
  oldStatusCode: number | null;
  oldStatusLabel: string | null;
  newStatusCode: number;
  newStatusLabel: string;
  changedByName: string;
  note: string | null;
  changedAt: string;
}

export interface OrderShipmentDto {
  cargoCompanyId: number;
  cargoCompanyName: string;
  trackingNumber: string;
  trackingUrl: string;
  shippedAt: string;
  description: string | null;
}

export interface OrderListItemDto {
  id: string;
  orderNumber: string;
  dealerId: string;
  dealerCompanyName: string;
  statusCode: number;
  statusLabel: string;
  isOpen: boolean;
  itemCount: number;
  totalAmount: number;
  createdAt: string;
  updatedAt: string;
  cargoCompanyName: string | null;
  trackingNumber: string | null;
  trackingUrl: string | null;
}

export interface OrderDetailDto {
  id: string;
  orderNumber: string;
  dealerId: string;
  dealerCompanyName: string;
  dealerFullName: string;
  dealerEmail: string;
  dealerPhone: string | null;
  dealerCity: string | null;
  statusCode: number;
  statusLabel: string;
  isOpen: boolean;
  totalAmount: number;
  dealerNote: string | null;
  createdAt: string;
  updatedAt: string;
  items: OrderItemDto[];
  statusHistory: OrderStatusHistoryDto[];
  shipment: OrderShipmentDto | null;
}

export type DealerOrderGroup = 'all' | 'new' | 'preparing' | 'shipped' | 'completed' | 'cancelled';

export const ORDER_STATUS_OPTIONS = [
  { code: 1, label: 'Yeni Sipariş' },
  { code: 2, label: 'Onay Bekliyor' },
  { code: 3, label: 'Onaylandı' },
  { code: 4, label: 'Hazırlanıyor' },
  { code: 5, label: 'Kargoya Verildi' },
  { code: 6, label: 'Tamamlandı' },
  { code: 7, label: 'İptal Edildi' }
] as const;
