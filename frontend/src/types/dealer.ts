export interface DealerRecentOrderDto {
  id: string;
  orderNumber: string;
  statusCode: number;
  statusLabel: string;
  isOpen: boolean;
  itemCount: number;
  totalAmount: number;
  createdAt: string;
  cargoCompanyName: string | null;
  trackingNumber: string | null;
  trackingUrl: string | null;
}

export interface DealerDashboardDto {
  dealerId: string;
  companyName: string;
  city: string | null;
  totalOrders: number;
  pendingOrders: number;
  preparingOrders: number;
  shippedOrders: number;
  completedOrders: number;
  cancelledOrders: number;
  openOrdersCount: number;
  totalOrderAmount: number;
  cartItemCount: number;
  recentOrders: DealerRecentOrderDto[];
}
