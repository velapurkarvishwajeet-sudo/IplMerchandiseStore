const API_BASE_URL =
  import.meta.env.VITE_API_BASE_URL ?? "https://localhost:7163";

const TOKEN_KEY = "ipl_merch_access_token";

export class ApiError extends Error {
  public readonly status: number;

  constructor(
    message: string,
    status: number,
  ) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

const identityValidationMessages: Record<string, string> = {
  PasswordRequiresNonAlphanumeric:
    "Password must include at least one symbol, such as ! or #.",
  PasswordRequiresDigit: "Password must include at least one number.",
  PasswordRequiresLower: "Password must include at least one lowercase letter.",
  PasswordRequiresUpper: "Password must include at least one uppercase letter.",
  PasswordTooShort: "Password must be at least 8 characters long.",
  PasswordRequiresUniqueChars:
    "Choose a password with more varied characters.",
  DuplicateEmail:
    "An account with this email already exists. Sign in or use another email.",
  DuplicateUserName:
    "An account with this email already exists. Sign in or use another email.",
  InvalidEmail: "Enter a valid email address.",
};

const validationFieldMessages: Record<string, string> = {
  email: "Check the email address and try again.",
  fullname: "Enter a valid full name.",
  phonenumber: "Enter a valid phone number.",
  password: "Check the password requirements and try again.",
  addressline1: "Enter a valid delivery address.",
  addressline2: "Check the second address line and try again.",
  city: "Enter a valid city.",
  statecode: "Enter a valid state code.",
  postalcode: "Enter a valid postal code.",
  price: "Enter a valid price.",
  quantity: "Enter a valid quantity.",
};

function getStatusErrorMessage(status: number, endpoint: string): string {
  if (status === 400) {
    return endpoint.endsWith("/auth/register")
      ? "Please check your registration details and password requirements."
      : "Please check the information you entered and try again.";
  }
  if (status === 401) {
    return endpoint.endsWith("/auth/login")
      ? "The email address or password is incorrect."
      : "Your session may have expired. Sign in again and retry.";
  }
  if (status === 403) {
    return "You do not have permission to perform this action.";
  }
  if (status === 404) {
    return "The requested item could not be found. Refresh the page and try again.";
  }
  if (status === 409) {
    return "This request conflicts with the latest information. Refresh and try again.";
  }
  if (status === 412) {
    return "This item has changed since you loaded it. Refresh and try again.";
  }
  if (status === 422) {
    return "Some of the information could not be accepted. Review it and try again.";
  }
  if (status === 429) {
    return "There have been too many attempts. Wait a moment and try again.";
  }
  if (status >= 500) {
    return "The service is temporarily unavailable. Please try again shortly.";
  }
  return "We could not complete this request. Please try again.";
}

function getApiErrorMessage(
  payload: unknown,
  status: number,
  endpoint: string,
): string {
  const fallback = getStatusErrorMessage(status, endpoint);
  if (!payload || typeof payload !== "object") {
    return fallback;
  }

  const problem = payload as {
    title?: unknown;
    detail?: unknown;
    errors?: unknown;
  };
  const validationMessages = new Set<string>();

  if (
    problem.errors &&
    typeof problem.errors === "object" &&
    !Array.isArray(problem.errors)
  ) {
    for (const field of Object.keys(problem.errors)) {
      const message =
        identityValidationMessages[field] ??
        validationFieldMessages[field.toLowerCase()];
      if (message) {
        validationMessages.add(message);
      }
    }
  }

  if (validationMessages.size > 0) {
    return [...validationMessages].join(" ");
  }

  const title =
    typeof problem.title === "string" ? problem.title.toLowerCase() : "";
  const detail =
    typeof problem.detail === "string" ? problem.detail.toLowerCase() : "";
  const description = `${title} ${detail}`;

  if (description.includes("account already exists")) {
    return "An account with this email already exists. Sign in or use another email.";
  }
  if (description.includes("authentication failed")) {
    return "The email address or password is incorrect.";
  }
  if (description.includes("price changed")) {
    return "Your cart prices have changed. Review the updated total before placing the order.";
  }
  if (description.includes("insufficient inventory")) {
    return "There is not enough stock for one or more items. Update your cart and try again.";
  }
  if (description.includes("sellable stock")) {
    return "There is not enough stock for that quantity. Try a smaller amount.";
  }
  if (
    description.includes("unavailable or inactive") ||
    description.includes("product or variant is unavailable") ||
    description.includes("not found or is inactive")
  ) {
    return "One or more items are no longer available. Update your cart and try again.";
  }
  if (description.includes("inventory was not found")) {
    return "Stock information for this item is unavailable. Refresh and try again.";
  }
  if (description.includes("shipping rate is not available")) {
    return "Delivery is not available for the selected address.";
  }
  if (description.includes("mobile number")) {
    return "Add a valid mobile number to your profile before checkout.";
  }
  if (description.includes("cannot checkout an empty cart")) {
    return "Your cart is empty. Add an item before checking out.";
  }
  if (description.includes("order cannot be cancelled")) {
    return "This order can no longer be cancelled.";
  }
  if (description.includes("checkout could not be completed")) {
    return "We could not place the order. Review your cart and delivery details, then try again.";
  }
  if (description.includes("invalid checkout request")) {
    return "Review your cart and delivery details before placing the order.";
  }
  if (description.includes("checkout reference not found")) {
    return "The selected delivery address or an item in your cart is no longer available. Review checkout details.";
  }
  if (description.includes("order not found")) {
    return "We could not find this order. Refresh the page and try again.";
  }
  if (description.includes("customer profile not found")) {
    return "Your customer profile is unavailable. Sign in again and retry.";
  }
  if (description.includes("product not found")) {
    return "This product is no longer available.";
  }
  if (description.includes("invalid continuation token")) {
    return "This list has changed. Refresh the page and try again.";
  }
  if (description.includes("invalid catalogue query")) {
    return "We could not load the catalogue. Refresh the page and try again.";
  }
  if (description.includes("cart mutation conflict")) {
    return "Your cart has changed. Refresh it before trying again.";
  }
  if (
    description.includes("cart was modified") ||
    description.includes("cart etag is stale")
  ) {
    return "Your cart has changed. Refresh it before trying again.";
  }
  if (description.includes("product was modified")) {
    return "This product has changed. Reload it and try again.";
  }
  if (description.includes("duplicate shipping rate")) {
    return "A shipping rate already exists for this state.";
  }
  if (description.includes("invalid shipping rate")) {
    return "Check the state code and shipping amount, then try again.";
  }
  if (description.includes("invalid customer address")) {
    return "Check the delivery address details and try again.";
  }
  if (description.includes("invalid customer profile")) {
    return "Check your name and phone number, then try again.";
  }
  if (description.includes("invalid product price")) {
    return "Enter a valid product price and try again.";
  }
  if (description.includes("invalid status transition")) {
    return "That order status change is not allowed. Refresh and check its current status.";
  }
  if (description.includes("duplicate")) {
    return "A record with these details already exists. Check the information and try again.";
  }

  return fallback;
}

async function apiRequest<T>(
  endpoint: string,
  method: string,
  body?: unknown,
  extraHeaders?: HeadersInit,
): Promise<T> {
  const token = localStorage.getItem(TOKEN_KEY);

  const headers: HeadersInit = {
    Accept: "application/json",
  };

  if (body !== undefined) {
    headers["Content-Type"] = "application/json";
  }

  if (token) {
    headers.Authorization = `Bearer ${token}`;
  }

  if (extraHeaders) {
    for (const [key, value] of Object.entries(extraHeaders)) {
      headers[key] = String(value);
    }
  }

  let response: Response;
  try {
    response = await fetch(`${API_BASE_URL}${endpoint}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new Error("Unable to connect to the service. Check your connection and try again.");
  }

  if (!response.ok) {
    const responseText = await response.text();
    let payload: unknown;

    try {
      payload = JSON.parse(responseText);
    } catch {
      payload = undefined;
    }

    throw new ApiError(
      getApiErrorMessage(payload, response.status, endpoint),
      response.status,
    );
  }

  if (response.status === 204) {
    return undefined as T;
  }

  const responseText = await response.text();

  if (!responseText) {
    return undefined as T;
  }

  try {
    return JSON.parse(responseText) as T;
  } catch {
    throw new Error("The service returned an unexpected response. Please try again.");
  }
}

export function apiGet<T>(endpoint: string): Promise<T> {
  return apiRequest<T>(endpoint, "GET");
}

export function apiPost<T>(
  endpoint: string,
  body: unknown,
  extraHeaders?: HeadersInit,
): Promise<T> {
  return apiRequest<T>(endpoint, "POST", body, extraHeaders);
}

export function apiPut<T>(
  endpoint: string,
  body: unknown,
  extraHeaders?: HeadersInit,
): Promise<T> {
  return apiRequest<T>(endpoint, "PUT", body, extraHeaders);
}

export function apiDelete<T>(
  endpoint: string,
  extraHeaders?: HeadersInit,
): Promise<T> {
  return apiRequest<T>(endpoint, "DELETE", undefined, extraHeaders);
}