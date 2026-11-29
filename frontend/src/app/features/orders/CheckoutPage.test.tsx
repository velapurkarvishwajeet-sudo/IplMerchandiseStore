import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import CheckoutPage from "./CheckoutPage";

const mocks = vi.hoisted(() => ({
  addCustomerAddress: vi.fn(),
  checkout: vi.fn(),
  getCustomer: vi.fn(),
  getShippingRates: vi.fn(),
  refreshCart: vi.fn(),
}));

vi.mock("../auth/AuthContext", () => ({
  useAuth: () => ({ isAuthenticated: true }),
}));

vi.mock("../cart/CartContext", () => ({
  useCart: () => ({
    items: [
      {
        variantId: "variant-1",
        product: { name: "Team jersey" },
        quantity: 1,
        totalPrice: 1499,
      },
    ],
    subtotal: 1499,
    currentSubtotal: 1499,
    hasPriceChanges: false,
    isLoading: false,
    refreshCart: mocks.refreshCart,
  }),
}));

vi.mock("../customer/customerApi", () => ({
  addCustomerAddress: mocks.addCustomerAddress,
  getCustomer: mocks.getCustomer,
}));

vi.mock("./orderApi", () => ({
  checkout: mocks.checkout,
  getShippingRates: mocks.getShippingRates,
}));

beforeEach(() => {
  mocks.getCustomer.mockResolvedValue({
    addresses: [
      {
        id: "address-1",
        addressLine1: "1 Stadium Road",
        addressLine2: null,
        city: "Hyderabad",
        stateCode: "TS",
        postalCode: "500001",
        isDefault: true,
      },
    ],
  });
  mocks.getShippingRates.mockResolvedValue([
    { stateCode: "TS", shippingCharge: 99 },
  ]);
  mocks.checkout.mockResolvedValue({ id: "order-1" });
  mocks.refreshCart.mockResolvedValue(undefined);
});

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

describe("CheckoutPage order summary", () => {
  it("shows the selected address shipping charge and grand total", async () => {
    render(
      <MemoryRouter>
        <CheckoutPage />
      </MemoryRouter>,
    );

    expect(await screen.findByText("₹99")).toBeTruthy();
    expect(screen.getByText("Shipping")).toBeTruthy();
    expect(screen.getByText("₹1,598")).toBeTruthy();
  });

  it("refreshes the cart after checkout succeeds", async () => {
    render(
      <MemoryRouter>
        <CheckoutPage />
      </MemoryRouter>,
    );

    await screen.findByText("₹99");
    fireEvent.click(screen.getByRole("button", { name: "Place order" }));

    await waitFor(() => {
      expect(mocks.refreshCart).toHaveBeenCalledOnce();
    });
  });
});
