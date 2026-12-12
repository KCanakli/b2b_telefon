export interface OrderStatusStatDto {
  statusCode: number;
  statusKey: string;
  statusLabel: string;
  count: number;
  totalAmount: number;
}

export interface SalesTrendPointDto {
  isoDate: string;
  dateLabel: string;
  orderCount: number;
  totalAmount: number;
}

export interface RecentOrderDto {
  id: string;
  orderNumber: string;
  dealerCompanyName: string;
  statusCode: number;
  statusLabel: string;
  itemCount: number;
  totalAmount: number;
  createdAt: string;
  cargoCompanyName: string | null;
  trackingNumber: string | null;
}

export interface AdminDashboardDto {
  totalProducts: number;
  activeProducts: number;
  totalDealers: number;
  activeDealers: number;
  newOrders: number;
  pendingApprovalOrders: number;
  approvedOrders: number;
  preparingOrders: number;
  shippedOrders: number;
  completedOrders: number;
  cancelledOrders: number;
  totalOrderAmount: number;
  completedOrderAmount: number;
  statusDistribution: OrderStatusStatDto[];
  dailySalesTrend: SalesTrendPointDto[];
  recentOrders: RecentOrderDto[];
}

export interface AdminDealerDto {
  id: string;
  userId: string;
  email: string;
  fullName: string;
  companyName: string;
  taxNumber: string | null;
  taxOffice: string | null;
  phone: string | null;
  city: string | null;
  address: string | null;
  isActive: boolean;
  orderCount: number;
  totalOrderAmount: number;
  createdAt: string;
}

export interface CreateDealerPayload {
  email: string;
  password: string;
  fullName: string;
  companyName: string;
  taxNumber?: string;
  taxOffice?: string;
  phone?: string;
  city?: string;
  address?: string;
}

export interface UpdateDealerPayload {
  fullName: string;
  companyName: string;
  taxNumber?: string;
  taxOffice?: string;
  phone?: string;
  city?: string;
  address?: string;
}
