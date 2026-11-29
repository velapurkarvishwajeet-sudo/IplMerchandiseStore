import { apiPost } from "../../services/api/apiClient";

export interface AuthResponse {
  userId: string;
  customerId: string;
  email: string;
  roles: string[];
  accessToken: string;
  expiresAtUtc: string;
}

export interface RegisterRequest {
  fullName: string;
  email: string;
  password: string;
  phoneNumber: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export async function registerCustomer(
  request: RegisterRequest,
): Promise<AuthResponse> {
  return apiPost<AuthResponse>("/api/auth/register", request);
}

export async function loginCustomer(
  request: LoginRequest,
): Promise<AuthResponse> {
  return apiPost<AuthResponse>("/api/auth/login", request);
}