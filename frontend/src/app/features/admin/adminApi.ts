import {
  apiDelete,
  apiGet,
  apiPost,
  apiPut,
} from "../../services/api/apiClient";

export interface Franchise {
  id: string;
  name: string;
  code: string;
  description: string | null;
  logoUrl: string | null;
  isActive: boolean;
}

export interface Inventory {
  id: string;
  franchiseId: string;
  productId: string;
  variantId: string;
  onHandQuantity: number;
  reservedQuantity: number;
  sellableQuantity: number;
  updatedAtUtc: string;
  etag: string | null;
}

export interface ProductVariant {
  id: string;
  sku: string;
  size: string | null;
  editionSize: number | null;
  isActive: boolean;
  availableQuantity: number | null;
  stockStatus: string | null;
  isAvailable: boolean | null;
}

export interface Product {
  id: string;
  franchiseId: string;
  name: string;
  description: string | null;
  productType: string;
  variants: ProductVariant[];
  price: number;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
  imageUrl: string | null;
  etag: string | null;
}

export interface ProductListing {
  items: Product[];
  continuationToken: string | null;
}

export interface AdminListing<T> {
  items: T[];
  continuationToken: string | null;
}

export interface ShippingRate {
  id: string;
  stateCode: string;
  stateName: string | null;
  shippingCharge: number;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface ProductRequest {
  franchiseId: string;
  name: string;
  description: string | null;
  imageUrl: string | null;
  productType: string;
  price: number;
  variants: Array<{
    id: string;
    sku: string;
    size: string | null;
    editionSize: number | null;
    isActive: boolean;
  }>;
  isActive: boolean;
}

export type UpdateProductRequest = Omit<ProductRequest, "franchiseId">;

export interface OrderItem {
  id: string;
  franchiseId: string;
  productId: string;
  productName: string;
  variantId: string;
  sku: string;
  size: string;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
}

export interface OrderStatusHistory {
  id: string;
  previousStatus: number | null;
  newStatus: number;
  remarks: string | null;
  changedAtUtc: string;
}

export interface AdminOrder {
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
  statusHistory: OrderStatusHistory[];
}

export interface OrderListing {
  items: AdminOrder[];
  continuationToken: string | null;
}

export function getFranchises(): Promise<Franchise[]> {
  return apiGet<Franchise[]>("/api/v1/Franchises/admin");
}

export function getAdminFranchisePage(options: {
  pageSize?: number;
  continuationToken?: string | null;
  search?: string;
  isActive?: boolean | null;
} = {}): Promise<AdminListing<Franchise>> {
  const params = new URLSearchParams({ pageSize: String(options.pageSize ?? 10) });
  if (options.continuationToken) params.set("continuationToken", options.continuationToken);
  if (options.search?.trim()) params.set("search", options.search.trim());
  if (options.isActive !== undefined && options.isActive !== null)
    params.set("isActive", String(options.isActive));
  return apiGet<AdminListing<Franchise>>(
    `/api/v1/Franchises/admin/page?${params.toString()}`,
  );
}

export function createFranchise(request: {
  name: string;
  code: string;
  description: string | null;
  logoUrl: string | null;
  isActive: boolean;
}): Promise<Franchise> {
  return apiPost<Franchise>("/api/v1/Franchises", request);
}

export function updateFranchise(
  franchiseId: string,
  request: {
    name: string;
    code: string;
    description: string | null;
    logoUrl: string | null;
    isActive: boolean;
  },
): Promise<Franchise> {
  return apiPut<Franchise>(
    `/api/v1/Franchises/${encodeURIComponent(franchiseId)}`,
    request,
  );
}

export function deactivateFranchise(franchiseId: string): Promise<void> {
  return apiDelete<void>(
    `/api/v1/Franchises/${encodeURIComponent(franchiseId)}`,
  );
}

export function createProduct(
  request: ProductRequest,
): Promise<Product> {
  return apiPost<Product>("/api/v1/products", request);
}

export function getAdminProducts(
  pageSize = 10,
  continuationToken?: string | null,
  filters: {
    search?: string;
    productType?: string;
    franchiseId?: string;
    isActive?: boolean | null;
  } = {},
): Promise<ProductListing> {
  const params = new URLSearchParams({ pageSize: String(pageSize) });
  if (continuationToken) params.set("continuationToken", continuationToken);
  if (filters.search?.trim()) params.set("search", filters.search.trim());
  if (filters.productType?.trim()) params.set("productType", filters.productType.trim());
  if (filters.franchiseId) params.set("franchiseId", filters.franchiseId);
  if (filters.isActive !== undefined && filters.isActive !== null)
    params.set("isActive", String(filters.isActive));
  return apiGet<ProductListing>(`/api/v1/products/admin?${params.toString()}`);
}

export async function getAllAdminProducts(): Promise<Product[]> {
  const products: Product[] = [];
  let continuationToken: string | null = null;
  do {
    const page = await getAdminProducts(50, continuationToken);
    products.push(...page.items);
    continuationToken = page.continuationToken;
  } while (continuationToken);
  return products;
}

export function updateProduct(
  franchiseId: string,
  productId: string,
  request: UpdateProductRequest,
  etag: string,
): Promise<Product> {
  return apiPut<Product>(
    `/api/v1/products/${encodeURIComponent(franchiseId)}/${encodeURIComponent(productId)}`,
    request,
    { "If-Match": etag },
  );
}

export function deactivateProduct(
  franchiseId: string,
  productId: string,
  etag: string,
): Promise<void> {
  return apiDelete<void>(
    `/api/v1/products/${encodeURIComponent(franchiseId)}/${encodeURIComponent(productId)}`,
    { "If-Match": etag },
  );
}

export function updateProductPrice(
  franchiseId: string,
  productId: string,
  price: number,
  etag: string,
): Promise<unknown> {
  return apiPut<unknown>(
    `/api/v1/products/${franchiseId}/${productId}/price`,
    { price, changeReason: 1 },
    { "If-Match": etag },
  );
}

export function getInventory(
  franchiseId?: string,
  productId?: string,
  variantId?: string,
): Promise<Inventory[]> {
  const params = new URLSearchParams();
  if (franchiseId) params.set("franchiseId", franchiseId);
  if (productId) params.set("productId", productId);
  if (variantId) params.set("variantId", variantId);
  const query = params.toString();
  return apiGet<Inventory[]>(
    `/api/v1/inventory${query ? `?${query}` : ""}`,
  );
}

export function getAdminInventoryPage(options: {
  franchiseId: string;
  pageSize?: number;
  continuationToken?: string | null;
  search?: string;
}): Promise<AdminListing<Inventory>> {
  const params = new URLSearchParams({
    franchiseId: options.franchiseId,
    pageSize: String(options.pageSize ?? 10),
  });
  if (options.continuationToken) params.set("continuationToken", options.continuationToken);
  if (options.search?.trim()) params.set("search", options.search.trim());
  return apiGet<AdminListing<Inventory>>(
    `/api/v1/inventory/admin/page?${params.toString()}`,
  );
}

export function adjustInventory(request: {
  franchiseId: string;
  productId: string;
  variantId: string;
  onHandQuantity: number;
  changeReason: number;
  remarks: string | null;
  referenceId: string | null;
}, etag: string): Promise<Inventory> {
  return apiPost<Inventory>(
    "/api/v1/inventory/adjustments",
    request,
    { "If-Match": etag },
  );
}

export function getShippingRates(): Promise<ShippingRate[]> {
  return apiGet<ShippingRate[]>("/api/v1/shipping-rates");
}

export function getAdminShippingRatesPage(options: {
  pageSize?: number;
  continuationToken?: string | null;
  search?: string;
  isActive?: boolean | null;
} = {}): Promise<AdminListing<ShippingRate>> {
  const params = new URLSearchParams({ pageSize: String(options.pageSize ?? 10) });
  if (options.continuationToken) params.set("continuationToken", options.continuationToken);
  if (options.search?.trim()) params.set("search", options.search.trim());
  if (options.isActive !== undefined && options.isActive !== null)
    params.set("isActive", String(options.isActive));
  return apiGet<AdminListing<ShippingRate>>(
    `/api/v1/shipping-rates/admin/page?${params.toString()}`,
  );
}

export function createShippingRate(request: {
  stateCode: string;
  stateName: string | null;
  shippingCharge: number;
}): Promise<unknown> {
  return apiPost<unknown>("/api/v1/shipping-rates", request);
}

export function updateShippingRate(
  stateCode: string,
  request: { stateName: string | null; shippingCharge: number },
): Promise<unknown> {
  return apiPut<unknown>(
    `/api/v1/shipping-rates/${stateCode}`,
    request,
  );
}

export function deactivateShippingRate(stateCode: string): Promise<unknown> {
  return apiDelete<unknown>(
    `/api/v1/shipping-rates/${encodeURIComponent(stateCode)}`,
  );
}

export function getAdminOrders(options: {
  pageSize?: number;
  continuationToken?: string | null;
  status?: number | null;
  search?: string;
  customer?: string;
  sortDirection?: "asc" | "desc";
} = {}): Promise<OrderListing> {
  const params = new URLSearchParams({
    pageSize: String(options.pageSize ?? 10),
  });
  if (options.continuationToken) params.set("continuationToken", options.continuationToken);
  if (options.status !== undefined && options.status !== null)
    params.set("status", String(options.status));
  if (options.search?.trim()) params.set("search", options.search.trim());
  if (options.customer?.trim()) params.set("customer", options.customer.trim());
  params.set("sortDirection", options.sortDirection ?? "desc");
  return apiGet<OrderListing>(`/api/v1/admin/orders?${params.toString()}`);
}

export function updateOrderStatus(
  customerId: string,
  orderId: string,
  status: number,
): Promise<unknown> {
  return apiPost<unknown>(
    `/api/v1/admin/orders/${customerId}/${orderId}/status/${status}`,
    {},
  );
}

export function reconcileCheckouts(): Promise<unknown> {
  return apiPost<unknown>(
    "/api/v1/admin/orders/reconcile-checkouts",
    {},
  );
}
