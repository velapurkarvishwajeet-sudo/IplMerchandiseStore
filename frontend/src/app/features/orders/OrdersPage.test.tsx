import { cleanup, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";

import OrdersPage from "./OrdersPage";

const mocks = vi.hoisted(() => ({
  getOrders: vi.fn(),
}));

vi.mock("../auth/AuthContext", () => ({
  useAuth: () => ({ isAuthenticated: true }),
}));

vi.mock("./orderApi", () => ({
  getOrders: mocks.getOrders,
}));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

describe("OrdersPage", () => {
  it("shows a colored status badge in the order summary", async () => {
    mocks.getOrders.mockResolvedValue({
      items: [
        {
          id: "order-1",
          orderNumber: "IPL-TEST-1",
          status: 6,
          grandTotal: 1598,
          createdAtUtc: "2026-01-01T00:00:00Z",
        },
      ],
      continuationToken: null,
    });

    render(
      <MemoryRouter>
        <OrdersPage />
      </MemoryRouter>,
    );

    expect(await screen.findByLabelText("Order status: Cancelled")).toBeTruthy();
  });
});
