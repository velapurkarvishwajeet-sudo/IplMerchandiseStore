import { cleanup, render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";

import OrderDetailsPage from "./OrderDetailsPage";
import type { Order } from "./orderApi";

const mocks = vi.hoisted(() => ({
  cancelOrder: vi.fn(),
  getOrder: vi.fn(),
}));

vi.mock("./orderApi", () => ({
  cancelOrder: mocks.cancelOrder,
  getOrder: mocks.getOrder,
}));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

describe("OrderDetailsPage summary", () => {
  it("shows the shipping charge separately from the grand total", async () => {
    const order: Order = {
      id: "order-1",
      orderNumber: "IPL-TEST-1",
      customerId: "customer-1",
      items: [
        {
          id: "item-1",
          franchiseId: "franchise-1",
          productId: "product-1",
          productName: "Team jersey",
          variantId: "variant-1",
          sku: "SKU-1",
          size: "M",
          quantity: 1,
          unitPrice: 1499,
          totalPrice: 1499,
        },
      ],
      shippingAddress: {
        recipientName: "Test Customer",
        phoneNumber: "9876543210",
        addressLine1: "1 Stadium Road",
        addressLine2: null,
        city: "Hyderabad",
        stateCode: "TS",
        postalCode: "500001",
        country: "India",
      },
      status: 1,
      paymentMethod: 0,
      paymentStatus: 0,
      subtotal: 1499,
      shippingCharge: 99,
      grandTotal: 1598,
      totalQuantity: 1,
      createdAtUtc: "2026-01-01T00:00:00Z",
      updatedAtUtc: "2026-01-01T00:00:00Z",
      statusHistory: [],
    };
    mocks.getOrder.mockResolvedValue(order);

    render(
      <MemoryRouter initialEntries={["/orders/order-1"]}>
        <Routes>
          <Route path="/orders/:orderId" element={<OrderDetailsPage />} />
        </Routes>
      </MemoryRouter>,
    );

    expect(await screen.findByText("₹99")).toBeTruthy();
    expect(screen.getByText("Shipping")).toBeTruthy();
    expect(screen.getByText("₹1,598")).toBeTruthy();
    const status = screen.getByLabelText("Order status: Confirmed");
    expect(status).toBeTruthy();
    expect(getComputedStyle(status).minWidth).toBe("112px");
    expect(getComputedStyle(status).whiteSpace).toBe("nowrap");
    expect(screen.getByRole("link", { name: /Back to orders/ })).toBeTruthy();

    const orderNumber = screen.getByRole("heading", { name: "IPL-TEST-1" });
    expect(getComputedStyle(orderNumber).whiteSpace).toBe("nowrap");
    expect(getComputedStyle(orderNumber).color).toBe("rgb(17, 24, 39)");
    expect(getComputedStyle(orderNumber).fontWeight).toBe("900");
  });
});
