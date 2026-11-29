import { cleanup, render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { afterEach, describe, expect, it, vi } from "vitest";

import StoreLayout from "./StoreLayout";

const authState = vi.hoisted(() => ({ isAdmin: false }));

vi.mock("../../features/auth/AuthContext", () => ({
  useAuth: () => ({ isAdmin: authState.isAdmin }),
}));

vi.mock("./Header", () => ({ default: () => null }));

afterEach(() => {
  authState.isAdmin = false;
  cleanup();
});

function renderStoreLayout() {
  return render(
    <MemoryRouter>
      <Routes>
        <Route element={<StoreLayout />}>
          <Route index element={<div>Page content</div>} />
        </Route>
      </Routes>
    </MemoryRouter>,
  );
}

describe("StoreLayout", () => {
  it("hides the storefront footer for admins", () => {
    authState.isAdmin = true;
    renderStoreLayout();

    expect(screen.queryByRole("contentinfo")).toBeNull();
  });

  it("shows the storefront footer for customers", () => {
    renderStoreLayout();

    expect(screen.getByRole("contentinfo")).toBeTruthy();
  });
});
