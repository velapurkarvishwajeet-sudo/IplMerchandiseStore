import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { MemoryRouter, useLocation } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";

import Header from "./Header";

const authState = vi.hoisted(() => ({ isAdmin: false }));

vi.mock("../../features/cart/CartContext", () => ({
  useCart: () => ({ itemCount: 0 }),
}));

vi.mock("../../features/auth/AuthContext", () => ({
  useAuth: () => ({
    user: {
      userId: "user-1",
      customerId: "customer-1",
      email: "customer1@example.test",
      roles: ["Customer"],
      expiresAtUtc: "2099-01-01T00:00:00Z",
    },
    isAuthenticated: true,
    isAdmin: authState.isAdmin,
    logout: vi.fn(),
  }),
}));

vi.mock("../../features/customer/customerApi", () => ({
  getCustomer: vi.fn().mockResolvedValue({
    fullName: "Alex Morgan",
  }),
}));

afterEach(() => {
  authState.isAdmin = false;
  cleanup();
});

function renderHeader(initialEntry = "/") {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={[initialEntry]}>
        <Header />
        <CurrentRoute />
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

function CurrentRoute() {
  const { pathname, hash } = useLocation();
  return <output data-testid="current-route">{pathname}{hash}</output>;
}

describe("Header account navigation", () => {
  it("shows a customer initial instead of the email and removes Why us from navigation", async () => {
    renderHeader();

    expect(await screen.findByText("A")).toBeTruthy();
    expect(screen.getByText("MERCH STORE")).toBeTruthy();
    expect(screen.getByText("YOUR GAME. YOUR TEAM.")).toBeTruthy();
    expect(screen.queryByText("customer1@example.test")).toBeNull();
    expect(screen.queryByRole("button", { name: "Why us" })).toBeNull();
    expect(screen.getByRole("button", { name: "Home" }).querySelector("svg")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Shop" }).querySelector("svg")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Franchises" }).querySelector("svg")).toBeTruthy();
  });

  it("opens account links from the initial avatar", async () => {
    renderHeader();

    await screen.findByText("A");
    fireEvent.click(screen.getByRole("button", { name: "Open account menu" }));

    expect(await screen.findByRole("menuitem", { name: "Orders" })).toBeTruthy();
    expect(screen.getByRole("menuitem", { name: "Profile" })).toBeTruthy();
    expect(screen.getByRole("menuitem", { name: "Orders" }).querySelector("svg")).toBeTruthy();
    expect(screen.getByRole("menuitem", { name: "Profile" }).querySelector("svg")).toBeTruthy();
    expect(screen.getByRole("menuitem", { name: "Logout" }).querySelector("svg")).toBeTruthy();
  });

  it("navigates to the home page franchise section from another route", () => {
    renderHeader("/shop");

    fireEvent.click(screen.getByRole("button", { name: "Franchises" }));

    expect(screen.getByTestId("current-route").textContent).toBe("/#franchises");
  });

  it("hides customer links and profile inside the admin console", async () => {
    authState.isAdmin = true;
    renderHeader("/admin");

    await screen.findByText("C");
    expect(screen.getByText("ADMIN CONSOLE")).toBeTruthy();
    expect(screen.getByText("MANAGE THE STORE. SERVE THE FANS.")).toBeTruthy();
    expect(screen.queryByText("MADE FOR THE FANS. BUILT FOR THE GAME.")).toBeNull();
    expect(screen.queryByText("YOUR GAME. YOUR TEAM.")).toBeNull();
    expect(screen.queryByRole("button", { name: "Home" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Shop" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Franchises" })).toBeNull();
    expect(screen.queryByRole("button", { name: /Shopping bag/ })).toBeNull();

    fireEvent.click(screen.getByRole("button", { name: "Open account menu" }));
    expect(screen.queryByRole("menuitem", { name: "Orders" })).toBeNull();
    expect(screen.queryByRole("menuitem", { name: "Profile" })).toBeNull();
    expect(screen.queryByRole("menuitem", { name: "Admin" })).toBeNull();
    expect(screen.getByRole("menuitem", { name: "Logout" })).toBeTruthy();
  });

  it("keeps customer links hidden for admins outside the admin console", async () => {
    authState.isAdmin = true;
    renderHeader("/");

    expect(screen.queryByRole("button", { name: "Home" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Shop" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Franchises" })).toBeNull();
    expect(screen.queryByRole("button", { name: /Shopping bag/ })).toBeNull();

    fireEvent.click(screen.getByRole("button", { name: "Open account menu" }));
    expect(screen.queryByRole("menuitem", { name: "Orders" })).toBeNull();
    expect(screen.queryByRole("menuitem", { name: "Profile" })).toBeNull();
    expect(screen.getByRole("menuitem", { name: "Admin" })).toBeTruthy();
    expect(screen.getByRole("menuitem", { name: "Logout" })).toBeTruthy();
  });
});
