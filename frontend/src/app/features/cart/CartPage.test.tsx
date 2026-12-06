import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { MemoryRouter, useLocation } from "react-router-dom";

import CartPage from "./CartPage";

const mocks = vi.hoisted(() => ({
  isAuthenticated: true,
  cart: {
    items: [
      {
        cartItemId: "cart-item-1",
        product: {
          name: "Chennai jersey",
          imageUrl: null,
          category: "Jerseys",
          franchiseCode: "CSK",
          color: "#F9C80E",
          franchise: "Chennai Super Kings",
          variants: [
            { id: "variant-medium", editionSize: null as number | null },
          ],
        },
        variantId: "variant-medium",
        size: "M",
        quantity: 2,
        unitPrice: 1499,
        totalPrice: 2998,
      },
    ],
    itemCount: 2,
    subtotal: 2998,
    isLoading: false,
    error: "",
    updateQuantity: vi.fn(),
    removeItem: vi.fn(),
  },
}));

vi.mock("../auth/AuthContext", () => ({
  useAuth: () => ({ isAuthenticated: mocks.isAuthenticated }),
}));

vi.mock("./CartContext", () => ({
  useCart: () => mocks.cart,
}));

afterEach(cleanup);

beforeEach(() => {
  vi.clearAllMocks();
  mocks.isAuthenticated = true;
  mocks.cart.items[0].product.variants[0].editionSize = null;
  mocks.cart.updateQuantity.mockResolvedValue(undefined);
  mocks.cart.removeItem.mockResolvedValue(undefined);
});

function LocationDisplay() {
  const location = useLocation();
  return <output data-testid="location">{`${location.pathname}${location.search}`}</output>;
}

function renderCart() {
  return render(
    <MemoryRouter initialEntries={["/cart"]}>
      <CartPage />
      <LocationDisplay />
    </MemoryRouter>,
  );
}

describe("CartPage", () => {
  it("updates an item's quantity", () => {
    renderCart();

    fireEvent.click(screen.getByRole("button", { name: "Increase item quantity" }));

    expect(mocks.cart.updateQuantity).toHaveBeenCalledWith("variant-medium", 3);
  });

  it("shows a clear message when increasing a limited-edition item's quantity", async () => {
    mocks.cart.items[0].product.variants[0].editionSize = 500;
    renderCart();

    fireEvent.click(screen.getByRole("button", { name: "Increase item quantity" }));

    expect((await screen.findByRole("alert")).textContent).toContain(
      "Limited-edition items are limited to 1 per cart. You can only keep one of this item in your cart.",
    );
    expect(mocks.cart.updateQuantity).not.toHaveBeenCalled();
  });

  it("shows a cart action failure to the customer", async () => {
    mocks.cart.updateQuantity.mockRejectedValue(new Error("Cart update failed."));
    renderCart();

    fireEvent.click(screen.getByRole("button", { name: "Increase item quantity" }));

    expect((await screen.findByRole("alert")).textContent).toContain(
      "Cart update failed.",
    );
  });

  it("redirects signed-out customers to sign in with the cart as the return path", () => {
    mocks.isAuthenticated = false;
    renderCart();

    fireEvent.click(screen.getByRole("button", { name: "Sign in" }));

    expect(screen.getByTestId("location").textContent).toBe(
      "/login?returnTo=%2Fcart",
    );
  });
});
