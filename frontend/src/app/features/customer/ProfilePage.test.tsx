import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { MemoryRouter } from "react-router-dom";

import ProfilePage from "./ProfilePage";

const mocks = vi.hoisted(() => ({
  isAuthenticated: true,
  getCustomer: vi.fn(),
  addCustomerAddress: vi.fn(),
  deleteCustomerAddress: vi.fn(),
  setDefaultCustomerAddress: vi.fn(),
  updateCustomerAddress: vi.fn(),
  updateCustomerProfile: vi.fn(),
}));

vi.mock("../auth/AuthContext", () => ({
  useAuth: () => ({ isAuthenticated: mocks.isAuthenticated }),
}));

vi.mock("./customerApi", () => ({
  addCustomerAddress: mocks.addCustomerAddress,
  deleteCustomerAddress: mocks.deleteCustomerAddress,
  getCustomer: mocks.getCustomer,
  setDefaultCustomerAddress: mocks.setDefaultCustomerAddress,
  updateCustomerAddress: mocks.updateCustomerAddress,
  updateCustomerProfile: mocks.updateCustomerProfile,
}));

afterEach(cleanup);

beforeEach(() => {
  vi.clearAllMocks();
  mocks.isAuthenticated = true;
  mocks.getCustomer.mockResolvedValue({
    id: "customer-1",
    fullName: "Test Customer",
    phoneNumber: null,
    isActive: true,
    createdAtUtc: "2026-01-01T00:00:00Z",
    addresses: [],
  });
  mocks.addCustomerAddress.mockResolvedValue(undefined);
  mocks.updateCustomerProfile.mockResolvedValue(undefined);
});

describe("ProfilePage", () => {
  it("loads the customer profile and submits profile updates", async () => {
    render(
      <MemoryRouter>
        <ProfilePage />
      </MemoryRouter>,
    );

    const nameInput = await screen.findByLabelText(/Full name/);
    expect((nameInput as HTMLInputElement).value).toBe("Test Customer");

    fireEvent.change(nameInput, {
      target: { value: "Updated Customer" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Save profile" }));

    expect(await screen.findByRole("alert")).toBeTruthy();
    expect(mocks.updateCustomerProfile).toHaveBeenCalledWith({
      fullName: "Updated Customer",
      phoneNumber: null,
    });
  });
});
