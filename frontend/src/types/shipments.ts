export interface CargoCompanyDto {
  id: number;
  name: string;
  providerCode: string;
  trackingUrlTemplate: string;
  isActive: boolean;
  shipmentCount: number;
}

export interface AdminShipmentListItemDto {
  shipmentId: string;
  orderId: string;
  orderNumber: string;
  dealerCompanyName: string;
  orderStatusCode: number;
  orderStatusLabel: string;
  orderTotalAmount: number;
  cargoCompanyId: number;
  cargoCompanyName: string;
  trackingNumber: string;
  trackingUrl: string;
  shippedAt: string;
  description: string | null;
  updatedAt: string;
}

export interface SaveCargoCompanyPayload {
  name: string;
  providerCode: string;
  trackingUrlTemplate: string;
  isActive: boolean;
}

export interface UpsertShipmentPayload {
  cargoCompanyId: number;
  trackingNumber: string;
  shippedAt?: string;
  description?: string;
  markOrderAsShipped: boolean;
}
