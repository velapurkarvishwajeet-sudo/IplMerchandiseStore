import { cleanup, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { MemoryRouter } from "react-router-dom";

import AppRoutes from "./AppRoutes";

const authState = vi.hoisted(() => ({
  isAdmin: false,
  isAuthenticated: false,
  roles: [] as string[],
}));

vi.mock("./features/auth/AuthContext", () => ({
  useAuth: () => ({
    isAdmin: authState.isAdmin,
    isAuthenticated: authState.isAuthenticated,
    user: { roles: authState.roles },
  }),
}));

vi.mock("./components/layout/StoreLayout", async () => {
  const { Outlet } = await import("react-router-dom");
  return { default: () => <Outlet /> };
});

vi.mock("./features/home/HomePage", () => ({
  default: () => <div>Store home</div>,
}));

vi.mock("./features/admin/AdminPage", () => ({
  default: () => <div>Admin console</div>,
}));

afterEach(() => {
  cleanup();
  authState.isAdmin = false;
  authState.isAuthenticated = false;
  authState.roles = [];
});

function renderRoutes() {
  return render(
    <MemoryRouter initialEntries={["/"]}>
      <AppRoutes />
    </MemoryRouter>,
  );
}

describe("AppRoutes landing page", () => {
  it("sends an authenticated admin to the admin console", async () => {
    authState.isAdmin = true;
    authState.isAuthenticated = true;
    authState.roles = ["Admin"];

    renderRoutes();

    expect(await screen.findByText("Admin console")).toBeTruthy();
    expect(screen.queryByText("Store home")).toBeNull();
  });

  it("keeps the storefront home page for customers and signed-out visitors", () => {
    renderRoutes();

    expect(screen.getByText("Store home")).toBeTruthy();
    expect(screen.queryByText("Admin console")).toBeNull();
  });
});
