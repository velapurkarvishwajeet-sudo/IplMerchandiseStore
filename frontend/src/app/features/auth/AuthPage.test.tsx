import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { MemoryRouter } from "react-router-dom";

import AuthPage from "./AuthPage";
import { useAuth } from "./AuthContext";

vi.mock("./AuthContext", () => ({
  useAuth: vi.fn(),
}));

describe("AuthPage registration errors", () => {
  const register = vi.fn();

  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(useAuth).mockReturnValue({
      user: null,
      isAuthenticated: false,
      isAdmin: false,
      login: vi.fn(),
      register,
      logout: vi.fn(),
    });
  });

  it("shows the specific password policy message returned by the API", async () => {
    register.mockRejectedValue(
      new Error(
        "Password must include at least one symbol, such as ! or #.",
      ),
    );

    render(
      <MemoryRouter>
        <AuthPage mode="register" />
      </MemoryRouter>,
    );

    fireEvent.change(screen.getByLabelText(/Full name/), {
      target: { value: "Sample Customer" },
    });
    fireEvent.change(screen.getByLabelText(/Email address/), {
      target: { value: "customer@example.com" },
    });
    fireEvent.change(screen.getByLabelText(/Phone number/), {
      target: { value: "+919876543210" },
    });
    fireEvent.change(screen.getByLabelText(/Password/), {
      target: { value: "Password123" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Create account" }));

    await waitFor(() => {
      expect(
        screen.getByRole("alert").textContent,
      ).toContain("Password must include at least one symbol, such as ! or #.");
    });
  });
});
