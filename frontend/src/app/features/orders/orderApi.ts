import { apiGet, apiPost } from "../../services/api/apiClient";

export interface OrderItem {
  id: string;
  franchiseId: string;
  productId: string;
  productName: string;
  variantId: string;
  sku: string;
  size: string | null;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
}

export interface Order {
  id: string;
  orderNumber: string;
  customerId: string;
  items: OrderItem[];
  shippingAddress: {
    recipientName: string;
    phoneNumber: string;
    addressLine1: string;
    addressLine2: string | null;
    city: string;
    stateCode: string;
    postalCode: string;
    country: string;
  };
  status: number;
  paymentMethod: number;
  paymentStatus: number;
  subtotal: number;
  shippingCharge: number;
  grandTotal: number;
  totalQuantity: number;
  createdAtUtc: string;
  updatedAtUtc: string;
  statusHistory: Array<{
    id: string;
    previousStatus: number;
    newStatus: number;
    remarks: string | null;
    changedAtUtc: string;
  }>;
}

export interface OrderListing {
  items: Order[];
  continuationToken: string | null;
}

export interface ShippingRate {
  stateCode: string;
  shippingCharge: number;
}

export interface CheckoutRequest {
  addressId: string;
  idempotencyKey?: string | null;
  acceptedSubtotal?: number | null;
}

export function checkout(request: CheckoutRequest): Promise<Order> {
  const key =
    request.idempotencyKey ??
    (typeof crypto !== "undefined" && "randomUUID" in crypto
      ? crypto.randomUUID()
      : `${Date.now()}-${Math.random().toString(36).slice(2)}`);

  return apiPost<Order>(
    "/api/v1/orders/checkout",
    { ...request, idempotencyKey: key },
    { "Idempotency-Key": key },
  );
}

export function getShippingRates(): Promise<ShippingRate[]> {
  return apiGet<ShippingRate[]>("/api/v1/shipping-rates?activeOnly=true");
}

export function getOrders(
  continuationToken?: string | null,
): Promise<OrderListing> {
  const params = new URLSearchParams({ pageSize: "20" });
  if (continuationToken) {
    params.set("continuationToken", continuationToken);
  }
  return apiGet<OrderListing>(`/api/v1/orders?${params.toString()}`);
}

export function getOrder(orderId: string): Promise<Order> {
  return apiGet<Order>(`/api/v1/orders/${orderId}`);
}

export function cancelOrder(orderId: string): Promise<{ message: string }> {
  return apiPost<{ message: string }>(
    `/api/v1/orders/${orderId}/cancel`,
    {},
  );
}
