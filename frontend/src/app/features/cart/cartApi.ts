import {
  ApiError,
  apiDelete,
  apiGet,
  apiPost,
  apiPut,
} from "../../services/api/apiClient";

export interface ApiCartItem {
  id: string;
  productId: string;
  variantId: string;
  quantity: number;
  unitPriceAtAdd: number;
  availableQuantityAtAdd: number;
  totalPrice: number;
  currentUnitPrice?: number | null;
  isPriceChanged?: boolean;
}

export interface ApiCart {
  id: string;
  customerId: string;
  items: ApiCartItem[];
  totalQuantity: number;
  totalAmount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
  etag?: string | null;
}

export interface CartItemRequest {
  franchiseId: string;
  productId: string;
  variantId: string;
  quantity: number;
}

export interface UpdateCartItemRequest {
  quantity: number;
}

export interface CartMessageResponse {
  message: string;
  etag?: string | null;
}

function createIdempotencyKey(): string {
  if (typeof crypto !== "undefined" && "randomUUID" in crypto) {
    return crypto.randomUUID();
  }

  return `${Date.now()}-${Math.random().toString(36).slice(2)}`;
}

function mutationHeaders(
  etag: string | null | undefined,
  createIfMissing = false,
  idempotencyKey = createIdempotencyKey(),
): HeadersInit {
  const headers: HeadersInit = {
    "Idempotency-Key": idempotencyKey,
  };

  if (etag) {
    headers["If-Match"] = etag;
  } else if (createIfMissing) {
    headers["If-None-Match"] = "*";
  }

  return headers;
}

export function getCustomerCart(): Promise<ApiCart> {
  return apiGet<ApiCart>("/api/v1/cart");
}

async function mutateCart(
  etag: string | null | undefined,
  createIfMissing: boolean,
  mutation: (
    currentEtag: string | null | undefined,
    idempotencyKey: string,
  ) => Promise<CartMessageResponse>,
): Promise<CartMessageResponse> {
  let currentEtag = etag;
  if (!currentEtag && !createIfMissing) {
    currentEtag = (await getCustomerCart()).etag;
    if (!currentEtag) {
      throw new Error("The current cart version is unavailable. Reload your cart and try again.");
    }
  }

  const idempotencyKey = createIdempotencyKey();

  try {
    return await mutation(currentEtag, idempotencyKey);
  } catch (error) {
    if (!(error instanceof ApiError) || error.status !== 412) {
      throw error;
    }

    const currentCart = await getCustomerCart();
    if (!currentCart.etag) {
      throw new Error(
        "The current cart version is unavailable. Reload your cart and try again.",
        { cause: error },
      );
    }

    return mutation(currentCart.etag, idempotencyKey);
  }
}

export function addCartItem(
  request: CartItemRequest,
  etag?: string | null,
): Promise<CartMessageResponse> {
  return mutateCart(
    etag,
    true,
    (currentEtag, idempotencyKey) =>
      apiPost<CartMessageResponse>(
        "/api/v1/cart/items",
        request,
        mutationHeaders(currentEtag, true, idempotencyKey),
      ),
  );
}

export function updateCartItem(
  variantId: string,
  request: UpdateCartItemRequest,
  etag?: string | null,
): Promise<CartMessageResponse> {
  return mutateCart(
    etag,
    false,
    (currentEtag, idempotencyKey) =>
      apiPut<CartMessageResponse>(
        `/api/v1/cart/items/${variantId}`,
        request,
        mutationHeaders(currentEtag, false, idempotencyKey),
      ),
  );
}

export function deleteCartItem(
  variantId: string,
  etag?: string | null,
): Promise<CartMessageResponse> {
  return mutateCart(
    etag,
    false,
    (currentEtag, idempotencyKey) =>
      apiDelete<CartMessageResponse>(
        `/api/v1/cart/items/${variantId}`,
        mutationHeaders(currentEtag, false, idempotencyKey),
      ),
  );
}

export function clearCustomerCart(
  etag?: string | null,
): Promise<CartMessageResponse> {
  return mutateCart(
    etag,
    false,
    (currentEtag, idempotencyKey) =>
      apiDelete<CartMessageResponse>(
        "/api/v1/cart",
        mutationHeaders(currentEtag, false, idempotencyKey),
      ),
  );
}