import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes, useLocation } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";

import ShopPage from "./ShopPage";

vi.mock("./useCatalogue", () => ({
  useCatalogue: () => ({
    data: {
      franchises: [
        {
          id: "franchise-csk",
          name: "Chennai Super Kings",
          shortName: "CSK",
          color: "#F9C80E",
          accentColor: "#172554",
        },
        {
          id: "franchise-kkr",
          name: "Kolkata Knight Riders",
          shortName: "KKR",
          color: "#6D28D9",
          accentColor: "#FACC15",
        },
      ],
      products: [
        {
          id: "product-csk",
          name: "CSK jersey",
          description: "",
          franchise: "Chennai Super Kings",
          franchiseId: "franchise-csk",
          franchiseCode: "CSK",
          category: "Jerseys",
          price: 2499,
          color: "#F9C80E",
          number: "07",
          isNew: false,
          isFeatured: true,
          createdAt: "2026-01-01T00:00:00Z",
          variants: [],
        },
        {
          id: "product-kkr",
          name: "KKR jersey",
          description: "",
          franchise: "Kolkata Knight Riders",
          franchiseId: "franchise-kkr",
          franchiseCode: "KKR",
          category: "Jerseys",
          price: 2499,
          color: "#6D28D9",
          number: "12",
          isNew: false,
          isFeatured: true,
          createdAt: "2026-01-01T00:00:00Z",
          variants: [],
        },
      ],
      featuredProducts: [],
    },
    isLoading: false,
    isError: false,
    error: null,
    refetch: vi.fn(),
  }),
}));

afterEach(cleanup);

function CurrentSearch() {
  const location = useLocation();
  return <output data-testid="current-search">{location.search}</output>;
}

function renderShop(initialEntry: string) {
  return render(
    <MemoryRouter initialEntries={[initialEntry]}>
      <Routes>
        <Route
          path="/shop"
          element={
            <>
              <ShopPage />
              <CurrentSearch />
            </>
          }
        />
      </Routes>
    </MemoryRouter>,
  );
}

describe("ShopPage franchise filter", () => {
  it("uses a franchise passed in the URL", () => {
    renderShop("/shop?franchiseId=franchise-kkr");

    expect(screen.getByText("KKR jersey")).toBeTruthy();
    expect(screen.queryByText("CSK jersey")).toBeNull();
    expect(screen.getByRole("combobox", { name: "Franchise" }).textContent).toContain(
      "KKR - Kolkata Knight Riders",
    );
  });

  it("keeps the selected franchise in the URL when the filter changes", async () => {
    renderShop("/shop");

    fireEvent.mouseDown(screen.getByRole("combobox", { name: "Franchise" }));
    fireEvent.click(await screen.findByRole("option", { name: "KKR - Kolkata Knight Riders" }));

    expect(screen.getByTestId("current-search").textContent).toBe(
      "?franchiseId=franchise-kkr",
    );
    expect(screen.getByText("KKR jersey")).toBeTruthy();
    expect(screen.queryByText("CSK jersey")).toBeNull();
  });
});
