/* eslint-disable react-refresh/only-export-components */
import {
  createContext,
  useCallback,
  useContext,
  useMemo,
  useState,
} from "react";
import type { PropsWithChildren } from "react";

import {
  loginCustomer,
  registerCustomer,
} from "./authApi";
import type {
  AuthResponse,
  LoginRequest,
  RegisterRequest,
} from "./authApi";

const TOKEN_KEY = "ipl_merch_access_token";
const USER_KEY = "ipl_merch_user";

export interface AuthUser {
  userId: string;
  customerId: string;
  email: string;
  roles: string[];
  expiresAtUtc: string;
}

interface AuthContextValue {
  user: AuthUser | null;
  isAuthenticated: boolean;
  isAdmin: boolean;
  login: (request: LoginRequest) => Promise<void>;
  register: (request: RegisterRequest) => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

function getStoredUser(): AuthUser | null {
  try {
    const storedUser = localStorage.getItem(USER_KEY);

    if (!storedUser) {
      return null;
    }

    const user = JSON.parse(storedUser) as AuthUser;

    if (new Date(user.expiresAtUtc).getTime() <= Date.now()) {
      localStorage.removeItem(TOKEN_KEY);
      localStorage.removeItem(USER_KEY);
      return null;
    }

    if (!localStorage.getItem(TOKEN_KEY)) {
      return null;
    }

    return user;
  } catch {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    return null;
  }
}

function saveAuthentication(response: AuthResponse): AuthUser {
  const user: AuthUser = {
    userId: response.userId,
    customerId: response.customerId,
    email: response.email,
    roles: response.roles,
    expiresAtUtc: response.expiresAtUtc,
  };

  localStorage.setItem(TOKEN_KEY, response.accessToken);
  localStorage.setItem(USER_KEY, JSON.stringify(user));

  return user;
}

export function AuthProvider({ children }: PropsWithChildren) {
  const [user, setUser] = useState<AuthUser | null>(getStoredUser);

  const login = useCallback(async (request: LoginRequest) => {
    const response = await loginCustomer(request);
    setUser(saveAuthentication(response));
  }, []);

  const register = useCallback(async (request: RegisterRequest) => {
    const response = await registerCustomer(request);
    setUser(saveAuthentication(response));
  }, []);

  const logout = useCallback(() => {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    setUser(null);
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      isAuthenticated: user !== null,
      isAdmin: user?.roles.includes("Admin") ?? false,
      login,
      register,
      logout,
    }),
    [user, login, register, logout],
  );

  return (
    <AuthContext.Provider value={value}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);

  if (!context) {
    throw new Error("useAuth must be used within an AuthProvider.");
  }

  return context;
}