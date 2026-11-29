import { cleanup, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import AdminPage from "./AdminPage";

const adminApi = vi.hoisted(() => ({
  adjustInventory: vi.fn(),
  createFranchise: vi.fn(),
  createProduct: vi.fn(),
  createShippingRate: vi.fn(),
  deactivateFranchise: vi.fn(),
  deactivateProduct: vi.fn(),
  deactivateShippingRate: vi.fn(),
  getAdminFranchisePage: vi.fn(),
  getAdminInventoryPage: vi.fn(),
  getAdminOrders: vi.fn(),
  getAdminProducts: vi.fn(),
  getAdminShippingRatesPage: vi.fn(),
  getAllAdminProducts: vi.fn(),
  getFranchises: vi.fn(),
  getInventory: vi.fn(),
  getShippingRates: vi.fn(),
  reconcileCheckouts: vi.fn(),
  updateFranchise: vi.fn(),
  updateOrderStatus: vi.fn(),
  updateProduct: vi.fn(),
  updateShippingRate: vi.fn(),
}));

vi.mock("./adminApi", () => adminApi);

const franchises = [
  {
    id: "franchise-csk",
    name: "Chennai Super Kings",
    code: "CSK",
    description: "Chennai franchise",
    logoUrl: null,
    isActive: true,
  },
  {
    id: "franchise-old",
    name: "Archived Franchise",
    code: "OLD",
    description: null,
    logoUrl: null,
    isActive: false,
  },
];

const products = [{
  id: "product-jersey",
  franchiseId: "franchise-csk",
  name: "Home Jersey",
  description: null,
  productType: "Jersey",
  variants: [{
    id: "variant-medium",
    sku: "CSK-HOME-M",
    size: "M",
    editionSize: null,
    isActive: true,
    availableQuantity: 3,
    stockStatus: "InStock",
    isAvailable: true,
  }],
  price: 2999,
  isActive: true,
  createdAtUtc: "2025-01-01T00:00:00Z",
  updatedAtUtc: "2025-01-01T00:00:00Z",
  imageUrl: null,
  etag: '"product-etag"',
}];

const inventory = [{
  id: "inventory-1",
  franchiseId: "franchise-csk",
  productId: "product-jersey",
  variantId: "variant-medium",
  onHandQuantity: 5,
  reservedQuantity: 2,
  sellableQuantity: 3,
  updatedAtUtc: "2025-01-01T00:00:00Z",
  etag: '"inventory-etag"',
}];

const shippingRates = [{
  id: "shipping-TN",
  stateCode: "TN",
  stateName: "Tamil Nadu",
  shippingCharge: 99,
  isActive: true,
  createdAtUtc: "2025-01-01T00:00:00Z",
  updatedAtUtc: "2025-01-01T00:00:00Z",
}];

const orders = [{
  id: "order-1",
  orderNumber: "IPL-1001",
  customerId: "customer-1",
  items: [],
  shippingAddress: {
    recipientName: "Test Customer",
    phoneNumber: "0000000000",
    addressLine1: "1 Test Street",
    addressLine2: null,
    city: "Chennai",
    stateCode: "TN",
    postalCode: "600001",
    country: "India",
  },
  status: 0,
  paymentMethod: 0,
  paymentStatus: 0,
  subtotal: 2999,
  shippingCharge: 99,
  grandTotal: 3098,
  totalQuantity: 1,
  createdAtUtc: "2025-01-01T00:00:00Z",
  updatedAtUtc: "2025-01-01T00:00:00Z",
  statusHistory: [],
}];

afterEach(cleanup);

beforeEach(() => {
  vi.clearAllMocks();
  adminApi.getFranchises.mockResolvedValue(franchises);
  adminApi.getAdminFranchisePage.mockImplementation((options = {}) => ({
    items: franchises.filter((franchise) =>
      (!options.search ||
        franchise.name.toLowerCase().includes(options.search.toLowerCase()) ||
        franchise.code.toLowerCase().includes(options.search.toLowerCase())) &&
      (options.isActive === undefined || options.isActive === null ||
        franchise.isActive === options.isActive)),
    continuationToken: null,
  }));
  adminApi.getAdminProducts.mockImplementation((_pageSize, _token, filters = {}) => ({
    items: products.filter((product) =>
      (!filters.franchiseId || product.franchiseId === filters.franchiseId) &&
      (filters.isActive === undefined || filters.isActive === null ||
        product.isActive === filters.isActive) &&
      (!filters.search ||
        product.name.toLowerCase().includes(filters.search.toLowerCase()) ||
        product.productType.toLowerCase().includes(filters.search.toLowerCase()) ||
        product.variants.some((variant) => variant.sku.toLowerCase().includes(filters.search!.toLowerCase())))),
    continuationToken: null,
  }));
  adminApi.getAllAdminProducts.mockResolvedValue(products);
  adminApi.getAdminOrders.mockResolvedValue({
    items: orders,
    continuationToken: null,
  });
  adminApi.getAdminInventoryPage.mockResolvedValue({
    items: inventory,
    continuationToken: null,
  });
  adminApi.getAdminShippingRatesPage.mockResolvedValue({
    items: shippingRates,
    continuationToken: null,
  });
  adminApi.updateFranchise.mockResolvedValue(franchises[0]);
  adminApi.deactivateFranchise.mockResolvedValue(undefined);
  adminApi.updateProduct.mockResolvedValue(products[0]);
});

describe("AdminPage franchise management", () => {
  it("shows a searchable management table and accessible actions on each admin tab", async () => {
    render(<AdminPage />);

    expect(screen.queryByRole("heading", { name: "Admin console" })).toBeNull();
    await screen.findByText("Chennai Super Kings");
    expect(screen.queryByRole("columnheader", { name: "Actions" })).toBeNull();
    expect(screen.getByRole("table", { name: "All franchises" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Create franchise" })).toBeTruthy();
    for (const label of ["Franchises", "Products", "Inventory", "Shipping", "Orders"]) {
      expect(screen.getByRole("tab", { name: label }).querySelector("svg")).toBeTruthy();
    }

    fireEvent.click(screen.getByRole("tab", { name: "Products" }));
    expect(await screen.findByText("Home Jersey")).toBeTruthy();
    expect(screen.getByRole("table", { name: "All products" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Edit Home Jersey" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Create product" })).toBeTruthy();

    fireEvent.click(screen.getByRole("tab", { name: "Inventory" }));
    expect(await screen.findByText("Home Jersey")).toBeTruthy();
    expect(screen.getByText("M · CSK-HOME-M")).toBeTruthy();
    expect(screen.getByRole("table", { name: "Inventory records" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Adjust stock for Home Jersey" })).toBeTruthy();

    fireEvent.click(screen.getByRole("tab", { name: "Shipping" }));
    expect(await screen.findByText("Tamil Nadu")).toBeTruthy();
    expect(screen.getByRole("table", { name: "All shipping rates" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Edit TN" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Add shipping rate" })).toBeTruthy();

    fireEvent.click(screen.getByRole("tab", { name: "Orders" }));
    expect(await screen.findByText("IPL-1001")).toBeTruthy();
    expect(screen.getByRole("table", { name: "All customer orders" })).toBeTruthy();
    expect(screen.queryByRole("columnheader", { name: "Items" })).toBeNull();
    expect(screen.getByRole("cell", { name: "Test Customer" })).toBeTruthy();
    expect(screen.queryByRole("cell", { name: "customer-1" })).toBeNull();
    expect(screen.getByRole("button", { name: "View order IPL-1001" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Update IPL-1001 status" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Reconcile checkouts" })).toBeTruthy();
  });

  it("allows long order numbers to wrap in the table", async () => {
    const orderNumber = "IPL-20261129-C633D78C87E44650B97D3D1F28F1F177";
    adminApi.getAdminOrders.mockResolvedValue({
      items: [{ ...orders[0], orderNumber }],
      continuationToken: null,
    });

    render(<AdminPage />);
    fireEvent.click(screen.getByRole("tab", { name: "Orders" }));
    const orderCell = await screen.findByRole("cell", { name: orderNumber });

    expect(getComputedStyle(orderCell).whiteSpace).toBe("normal");
    expect(getComputedStyle(orderCell).overflowWrap).toBe("anywhere");
    expect(screen.getByRole("cell", { name: "Test Customer" })).toBeTruthy();
  });

  it("opens the management dialogs from each table", async () => {
    render(<AdminPage />);
    await screen.findByText("Chennai Super Kings");

    fireEvent.click(screen.getByRole("tab", { name: "Products" }));
    fireEvent.click(await screen.findByRole("button", { name: "Create product" }));
    const productDialog = screen.getByRole("dialog", { name: "Create product" });
    expect(within(productDialog).getByRole("textbox", { name: "Product name" })).toBeTruthy();
    fireEvent.click(within(productDialog).getByRole("button", { name: "Cancel" }));
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());

    fireEvent.click(screen.getByRole("tab", { name: "Inventory" }));
    fireEvent.click(await screen.findByRole("button", { name: "Adjust stock for Home Jersey" }));
    const inventoryDialog = screen.getByRole("dialog", { name: "Adjust inventory" });
    const onHandInput = within(inventoryDialog).getByRole("spinbutton", { name: "On-hand quantity" });
    expect((onHandInput as HTMLInputElement).value).toBe("5");
    fireEvent.change(onHandInput, { target: { value: "12" } });
    fireEvent.click(within(inventoryDialog).getByRole("button", { name: "Review adjustment" }));
    const confirmationDialog = screen.getByRole("dialog", { name: "Confirm inventory adjustment" });
    const confirmButton = within(confirmationDialog).getByRole("button", { name: "Confirm adjustment" });
    expect(adminApi.adjustInventory).not.toHaveBeenCalled();
    expect((confirmButton as HTMLButtonElement).disabled).toBe(true);
    fireEvent.change(
      within(confirmationDialog).getByRole("textbox", { name: "Type ADJUST to confirm" }),
      { target: { value: "ADJUST" } },
    );
    fireEvent.click(confirmButton);
    await waitFor(() => {
      expect(adminApi.adjustInventory).toHaveBeenCalledWith(
        expect.objectContaining({ onHandQuantity: 12 }),
        '"inventory-etag"',
      );
    });
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());

    fireEvent.click(screen.getByRole("tab", { name: "Shipping" }));
    fireEvent.click(await screen.findByRole("button", { name: "Add shipping rate" }));
    const shippingDialog = screen.getByRole("dialog", { name: "Add shipping rate" });
    expect(within(shippingDialog).getByRole("textbox", { name: "State code" })).toBeTruthy();
    fireEvent.click(within(shippingDialog).getByRole("button", { name: "Cancel" }));
    await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());

    fireEvent.click(screen.getByRole("tab", { name: "Orders" }));
    fireEvent.click(await screen.findByRole("button", { name: "View order IPL-1001" }));
    expect(screen.getByRole("dialog", { name: "Order details" })).toBeTruthy();
  });

  it("can reconcile inventory for an order that is already shipped", async () => {
    adminApi.getAdminOrders.mockResolvedValue({
      items: [{ ...orders[0], status: 4 }],
      continuationToken: null,
    });
    render(<AdminPage />);

    fireEvent.click(screen.getByRole("tab", { name: "Orders" }));
    fireEvent.click(await screen.findByRole("button", { name: "Reconcile inventory for IPL-1001" }));

    await waitFor(() => {
      expect(adminApi.updateOrderStatus).toHaveBeenCalledWith("customer-1", "order-1", 4);
    });
  });

  it("preserves a legacy product type when editing", async () => {
    const legacyProduct = { ...products[0], name: "Legacy Scarf", productType: "Scarf" };
    adminApi.getAdminProducts.mockResolvedValue({
      items: [legacyProduct],
      continuationToken: null,
    });
    render(<AdminPage />);

    fireEvent.click(await screen.findByRole("tab", { name: "Products" }));
    fireEvent.click(await screen.findByRole("button", { name: "Edit Legacy Scarf" }));
    const dialog = screen.getByRole("dialog", { name: "Edit product" });
    expect(
      within(dialog).getByRole("combobox", { name: "Product type" }).textContent?.includes("Scarf"),
    ).toBe(true);
    fireEvent.click(within(dialog).getByRole("button", { name: "Save changes" }));

    await waitFor(() => {
      expect(adminApi.updateProduct).toHaveBeenCalledWith(
        "franchise-csk",
        "product-jersey",
        expect.objectContaining({ productType: "Scarf" }),
        '"product-etag"',
      );
    });
  });

  it("defaults to the first active franchise and excludes inactive filter options", async () => {
    const secondActiveFranchise = {
      ...franchises[0],
      id: "franchise-rcb",
      name: "Royal Challengers Bengaluru",
      code: "RCB",
    };
    const secondActiveProduct = {
      ...products[0],
      id: "product-rcb-jersey",
      franchiseId: secondActiveFranchise.id,
      name: "RCB Jersey",
    };
    const archivedProduct = {
      ...products[0],
      id: "product-archived-cap",
      franchiseId: "franchise-old",
      name: "Archived Cap",
    };
    adminApi.getFranchises.mockResolvedValue([
      franchises[0],
      secondActiveFranchise,
      franchises[1],
    ]);
    adminApi.getAllAdminProducts.mockResolvedValue([
      products[0],
      secondActiveProduct,
      archivedProduct,
    ]);
    adminApi.getAdminProducts.mockImplementation((_pageSize, _token, filters = {}) => ({
      items: [products[0], secondActiveProduct, archivedProduct]
        .filter((product) => !filters.franchiseId || product.franchiseId === filters.franchiseId),
      continuationToken: null,
    }));
    render(<AdminPage />);

    fireEvent.click(await screen.findByRole("tab", { name: "Products" }));
    expect(await screen.findByText("Home Jersey")).toBeTruthy();
    expect(screen.queryByText("RCB Jersey")).toBeNull();
    expect(screen.queryByText("Archived Cap")).toBeNull();

    const franchiseFilter = screen.getByRole("combobox", { name: "Franchise" });
    expect(franchiseFilter.textContent).toContain("Chennai Super Kings");
    fireEvent.mouseDown(franchiseFilter);
    expect(screen.queryByRole("option", { name: "Archived Franchise" })).toBeNull();
    fireEvent.click(await screen.findByRole("option", { name: "Royal Challengers Bengaluru" }));

    expect(await screen.findByText("RCB Jersey")).toBeTruthy();
    expect(screen.queryByText("Home Jersey")).toBeNull();
    expect(screen.queryByText("Archived Cap")).toBeNull();
  });

  it("applies order search and status filters to the server query", async () => {
    render(<AdminPage />);
    fireEvent.click(await screen.findByRole("tab", { name: "Orders" }));
    await screen.findByText("IPL-1001");
    adminApi.getAdminOrders.mockClear();

    fireEvent.change(screen.getByRole("textbox", { name: "Search orders" }), {
      target: { value: "customer-1" },
    });

    fireEvent.click(screen.getByRole("button", { name: "Apply order filters" }));

    await waitFor(() => {
      expect(adminApi.getAdminOrders).toHaveBeenLastCalledWith({
        pageSize: 10,
        continuationToken: null,
        status: null,
        search: "customer-1",
        customer: "",
        sortDirection: "desc",
      });
    });

    fireEvent.mouseDown(screen.getByRole("combobox", { name: "Status" }));
    fireEvent.click(await screen.findByRole("option", { name: "Processing" }));
    await waitFor(() => {
      expect(adminApi.getAdminOrders).toHaveBeenLastCalledWith({
        pageSize: 10,
        continuationToken: null,
        status: 2,
        search: "customer-1",
        customer: "",
        sortDirection: "desc",
      });
    });

  });

  it("uses the selected page size and cursor when navigating orders", async () => {
    adminApi.getAdminOrders
      .mockResolvedValueOnce({ items: orders, continuationToken: null })
      .mockResolvedValueOnce({ items: orders, continuationToken: "cursor-next" })
      .mockResolvedValue({ items: orders, continuationToken: null });
    render(<AdminPage />);
    fireEvent.click(await screen.findByRole("tab", { name: "Orders" }));
    await screen.findByText("IPL-1001");

    fireEvent.mouseDown(screen.getByRole("combobox", { name: "Rows per page" }));
    fireEvent.click(await screen.findByRole("option", { name: "25" }));

    await waitFor(() => {
      expect(adminApi.getAdminOrders).toHaveBeenLastCalledWith({
        pageSize: 25,
        continuationToken: null,
        status: null,
        search: "",
        customer: "",
        sortDirection: "desc",
      });
    });

    fireEvent.click(screen.getByRole("button", { name: "Next page" }));
    await waitFor(() => {
      expect(adminApi.getAdminOrders).toHaveBeenLastCalledWith({
        pageSize: 25,
        continuationToken: "cursor-next",
        status: null,
        search: "",
        customer: "",
        sortDirection: "desc",
      });
    });
  });

  it("filters by customer and toggles placed-date sort on the server query", async () => {
    render(<AdminPage />);
    fireEvent.click(await screen.findByRole("tab", { name: "Orders" }));
    await screen.findByText("IPL-1001");
    adminApi.getAdminOrders.mockClear();

    fireEvent.change(screen.getByRole("textbox", { name: "Customer" }), {
      target: { value: "Alex Morgan" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Apply order filters" }));

    await waitFor(() => {
      expect(adminApi.getAdminOrders).toHaveBeenLastCalledWith({
        pageSize: 10,
        continuationToken: null,
        status: null,
        search: "",
        customer: "Alex Morgan",
        sortDirection: "desc",
      });
    });

    fireEvent.click(screen.getByRole("button", { name: "Placed" }));
    await waitFor(() => {
      expect(adminApi.getAdminOrders).toHaveBeenLastCalledWith({
        pageSize: 10,
        continuationToken: null,
        status: null,
        search: "",
        customer: "Alex Morgan",
        sortDirection: "asc",
      });
    });
  });

  it("lists all franchises and saves edited details", async () => {
    adminApi.getAdminInventoryPage.mockRejectedValue(
      new Error("A franchise ID is required for inventory queries."),
    );
    render(<AdminPage />);

    expect(await screen.findByText("Chennai Super Kings")).toBeTruthy();
    expect(screen.getByText("Archived Franchise")).toBeTruthy();
    expect(adminApi.getAdminInventoryPage).not.toHaveBeenCalled();

    fireEvent.click(
      screen.getByRole("button", { name: "Edit Chennai Super Kings" }),
    );
    const dialog = screen.getByRole("dialog", { name: "Update franchise" });
    fireEvent.change(within(dialog).getByRole("textbox", { name: "Name" }), {
      target: { value: "CSK Updated" },
    });
    fireEvent.click(within(dialog).getByRole("button", { name: "Save changes" }));

    await waitFor(() => {
      expect(adminApi.updateFranchise).toHaveBeenCalledWith(
        "franchise-csk",
        expect.objectContaining({
          name: "CSK Updated",
          code: "CSK",
          isActive: true,
        }),
      );
    });
  });

  it("opens the create form only when requested", async () => {
    render(<AdminPage />);

    await screen.findByText("Chennai Super Kings");
    expect(screen.queryByRole("textbox", { name: "Name" })).toBeNull();

    fireEvent.click(screen.getByRole("button", { name: "Create franchise" }));
    const dialog = screen.getByRole("dialog", { name: "Create franchise" });
    fireEvent.change(within(dialog).getByRole("textbox", { name: "Name" }), {
      target: { value: "Rajasthan Royals" },
    });
    fireEvent.change(within(dialog).getByRole("textbox", { name: "Code" }), {
      target: { value: "RR" },
    });
    fireEvent.click(
      within(dialog).getByRole("button", { name: "Create franchise" }),
    );

    await waitFor(() => {
      expect(adminApi.createFranchise).toHaveBeenCalledWith(
        expect.objectContaining({
          name: "Rajasthan Royals",
          code: "RR",
        }),
      );
    });
  });

  it("filters the franchise table by name or code", async () => {
    render(<AdminPage />);

    await screen.findByText("Chennai Super Kings");
    fireEvent.change(
      screen.getByRole("textbox", { name: "Search franchises" }),
      { target: { value: "CSK" } },
    );

    await waitFor(() => expect(adminApi.getAdminFranchisePage).toHaveBeenLastCalledWith({
      pageSize: 10,
      continuationToken: null,
      search: "CSK",
      isActive: null,
    }));
    expect(screen.getByText("Chennai Super Kings")).toBeTruthy();
    expect(screen.queryByText("Archived Franchise")).toBeNull();
  });

  it("requires typing DELETE before deactivating a franchise", async () => {
    render(<AdminPage />);

    await screen.findByText("Chennai Super Kings");
    fireEvent.click(
      screen.getByRole("button", { name: "Delete Chennai Super Kings" }),
    );

    const dialog = screen.getByRole("dialog", { name: "Delete franchise?" });
    const confirmButton = within(dialog).getByRole("button", {
      name: "Delete franchise",
    });
    expect((confirmButton as HTMLButtonElement).disabled).toBe(true);
    fireEvent.change(
      within(dialog).getByRole("textbox", { name: "Type DELETE to confirm" }),
      { target: { value: "DELETE" } },
    );
    fireEvent.click(confirmButton);

    await waitFor(() => {
      expect(adminApi.deactivateFranchise).toHaveBeenCalledWith("franchise-csk");
    });
    expect(screen.getByText("Archived Franchise")).toBeTruthy();
  });

  it("clears the top message when changing admin tabs", async () => {
    render(<AdminPage />);

    await screen.findByText("Chennai Super Kings");
    fireEvent.click(screen.getByRole("button", { name: "Create franchise" }));

    const dialog = screen.getByRole("dialog", { name: "Create franchise" });
    fireEvent.change(within(dialog).getByRole("textbox", { name: "Name" }), {
      target: { value: "New Franchise" },
    });
    fireEvent.change(within(dialog).getByRole("textbox", { name: "Code" }), {
      target: { value: "A" },
    });
    fireEvent.click(
      within(dialog).getByRole("button", { name: "Create franchise" }),
    );
    fireEvent.click(within(dialog).getByRole("button", { name: "Cancel" }));
    expect((await screen.findByRole("alert")).textContent).toContain(
      "Franchise code must be 2–5 uppercase letters.",
    );

    fireEvent.click(screen.getByRole("tab", { name: "Products" }));

    expect(screen.queryByRole("alert")).toBeNull();
  });
});
