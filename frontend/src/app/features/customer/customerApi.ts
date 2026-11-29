import {
  apiDelete,
  apiGet,
  apiPost,
  apiPut,
} from "../../services/api/apiClient";

export interface CustomerAddress {
  id: string;
  addressLine1: string;
  addressLine2: string | null;
  city: string;
  stateCode: string;
  postalCode: string;
  isDefault: boolean;
}

export interface Customer {
  id: string;
  fullName: string;
  phoneNumber: string | null;
  isActive: boolean;
  createdAtUtc: string;
  addresses: CustomerAddress[];
}

export interface AddAddressRequest {
  addressLine1: string;
  addressLine2?: string | null;
  city: string;
  stateCode: string;
  postalCode: string;
  isDefault?: boolean;
}

export interface UpdateProfileRequest {
  fullName: string;
  phoneNumber: string | null;
}

export type UpdateAddressRequest = AddAddressRequest;

export function getCustomer(): Promise<Customer> {
  return apiGet<Customer>("/api/v1/customers/me");
}

export function addCustomerAddress(
  request: AddAddressRequest,
): Promise<void> {
  return apiPost<void>("/api/v1/customers/me/addresses", request);
}

export function updateCustomerProfile(
  request: UpdateProfileRequest,
): Promise<void> {
  return apiPut<void>("/api/v1/customers/me", request);
}

export function updateCustomerAddress(
  addressId: string,
  request: UpdateAddressRequest,
): Promise<void> {
  return apiPut<void>(
    `/api/v1/customers/me/addresses/${addressId}`,
    request,
  );
}

export function deleteCustomerAddress(
  addressId: string,
): Promise<void> {
  return apiDelete<void>(
    `/api/v1/customers/me/addresses/${addressId}`,
  );
}

export function setDefaultCustomerAddress(
  addressId: string,
): Promise<void> {
  return apiPut<void>(
    `/api/v1/customers/me/addresses/${addressId}/default`,
    {},
  );
}
