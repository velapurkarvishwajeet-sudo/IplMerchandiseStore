import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { MemoryRouter, Route, Routes, useLocation } from "react-router-dom";

import ProductDetailsPage from "./ProductDetailsPage";

const mocks = vi.hoisted(() => ({
  isAuthenticated: true,
  addItem: vi.fn(),
  catalogue: {
    data: {
      products: [
        {
          id: "product-1",
          name: "Chennai home jersey",
          description: "Official team jersey.",
          franchise: "Chennai Super Kings",
          franchiseId: "franchise-csk",
          franchiseCode: "CSK",
          category: "Jerseys",
          price: 1499,
          color: "#F9C80E",
          number: "07",
          isNew: false,
          isFeatured: true,
          createdAt: "2026-01-01T00:00:00Z",
          variants: [
            { id: "variant-small", sku: "CSK-S", size: "S", editionSize: null as number | null, isActive: true },
            { id: "variant-large", sku: "CSK-L", size: "L", editionSize: null as number | null, isActive: true },
          ],
        },
      ],
    },
    isLoading: false,
    isError: false,
    error: null,
    refetch: vi.fn(),
  },
}));

vi.mock("../auth/AuthContext", () => ({
  useAuth: () => ({ isAuthenticated: mocks.isAuthenticated }),
}));

vi.mock("../cart/CartContext", () => ({
  useCart: () => ({ addItem: mocks.addItem }),
}));

vi.mock("../shop/useCatalogue", () => ({
  useCatalogue: () => mocks.catalogue,
}));

afterEach(cleanup);

beforeEach(() => {
  vi.clearAllMocks();
  mocks.isAuthenticated = true;
  mocks.catalogue.data.products[0].variants[0].editionSize = null;
  mocks.addItem.mockResolvedValue(undefined);
});

function LocationDisplay() {
  const location = useLocation();
  return <output data-testid="location">{`${location.pathname}${location.search}`}</output>;
}

function renderProductDetails() {
  return render(
    <MemoryRouter initialEntries={["/products/product-1"]}>
      <Routes>
        <Route
          path="/products/:productId"
          element={
            <>
              <ProductDetailsPage />
              <LocationDisplay />
            </>
          }
        />
        <Route path="*" element={<LocationDisplay />} />
      </Routes>
    </MemoryRouter>,
  );
}

describe("ProductDetailsPage", () => {
  it("shows an error when trying to add to cart without selecting a variant", async () => {
    renderProductDetails();

    fireEvent.click(screen.getByRole("button", { name: /Add to cart/ }));

    expect(await screen.findByText("Please select a size")).toBeTruthy();
    expect(mocks.addItem).not.toHaveBeenCalled();
  });

  it("adds the selected variant and quantity to the cart", async () => {
    renderProductDetails();

    fireEvent.click(screen.getByRole("button", { name: "L" }));
    fireEvent.click(screen.getByRole("button", { name: "Increase quantity" }));
    fireEvent.click(screen.getByRole("button", { name: "Increase quantity" }));
    fireEvent.click(screen.getByRole("button", { name: /Add to cart/ }));

    expect(await screen.findByText("Chennai home jersey added to cart")).toBeTruthy();
    expect(mocks.addItem).toHaveBeenCalledWith(
      expect.objectContaining({ id: "product-1" }),
      "variant-large",
      3,
    );
  });

  it("shows a clear message instead of adding multiple units of a limited edition", async () => {
    const variant = mocks.catalogue.data.products[0].variants[0];
    variant.editionSize = 500;
    renderProductDetails();

    fireEvent.click(screen.getByRole("button", { name: "S" }));
    fireEvent.click(screen.getByRole("button", { name: "Increase quantity" }));
    fireEvent.click(screen.getByRole("button", { name: /Add to cart/ }));

    expect(await screen.findByText(
      "Limited-edition items are limited to 1 per cart. Please reduce the quantity to 1.",
    )).toBeTruthy();
    expect(mocks.addItem).not.toHaveBeenCalled();
    variant.editionSize = null;
  });

  it("redirects signed-out customers to sign in and return to this product", () => {
    mocks.isAuthenticated = false;
    renderProductDetails();

    fireEvent.click(screen.getByRole("button", { name: "L" }));
    fireEvent.click(screen.getByRole("button", { name: /Add to cart/ }));

    expect(screen.getByTestId("location").textContent).toBe(
      "/login?returnTo=%2Fproducts%2Fproduct-1",
    );
    expect(mocks.addItem).not.toHaveBeenCalled();
  });
});
