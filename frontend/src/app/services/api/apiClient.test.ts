import { afterEach, describe, expect, it, vi } from "vitest";

import { apiPost } from "./apiClient";

describe("apiClient", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    localStorage.clear();
  });

  it("translates known password validation errors into safe guidance", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(
          JSON.stringify({
            title: "One or more validation errors occurred.",
            status: 400,
            errors: {
              PasswordRequiresNonAlphanumeric: [
                "Passwords must have at least one non alphanumeric character.",
              ],
            },
          }),
          {
            status: 400,
            headers: { "Content-Type": "application/problem+json" },
          },
        ),
      ),
    );

    const request = apiPost("/api/auth/register", {});
    await expect(request).rejects.toThrow(
      "Password must include at least one symbol, such as ! or #.",
    );
    await expect(request).rejects.not.toThrow(
      "PasswordRequiresNonAlphanumeric",
    );
  });

  it("does not display raw details for an unrecognized server error", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(
          JSON.stringify({
            title: "Internal server error",
            detail: "Cosmos account key: private-value",
          }),
          { status: 500 },
        ),
      ),
    );

    const request = apiPost("/api/auth/register", {});
    await expect(request).rejects.toThrow(
      "The service is temporarily unavailable. Please try again shortly.",
    );
    await expect(request).rejects.not.toThrow("private-value");
  });

  it("uses a clear sign-in reason for invalid credentials", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(
          JSON.stringify({
            title: "Authentication failed",
            detail: "Invalid email or password.",
          }),
          { status: 401 },
        ),
      ),
    );

    await expect(apiPost("/api/auth/login", {})).rejects.toThrow(
      "The email address or password is incorrect.",
    );
  });

  it("explains checkout price conflicts without displaying backend details", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(
          JSON.stringify({
            title: "Checkout could not be completed",
            detail: "The cart price changed after the inventory lookup.",
          }),
          { status: 409 },
        ),
      ),
    );

    const request = apiPost("/api/v1/orders/checkout", {});
    await expect(request).rejects.toThrow(
      "Your cart prices have changed. Review the updated total before placing the order.",
    );
    await expect(request).rejects.not.toThrow("inventory lookup");
  });

  it("replaces non-JSON server responses with a safe status message", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response("<html>private infrastructure details</html>", {
          status: 503,
        }),
      ),
    );

    await expect(apiPost("/api/auth/register", {})).rejects.toThrow(
      "The service is temporarily unavailable. Please try again shortly.",
    );
  });
});
