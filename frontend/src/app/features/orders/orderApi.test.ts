import { afterEach, describe, expect, it, vi } from "vitest";

import { checkout, getShippingRates } from "./orderApi";

describe("orderApi", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    localStorage.clear();
  });

  it("uses the same generated key in the checkout body and header", async () => {
    localStorage.setItem("ipl_merch_access_token", "test-token");
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(
        JSON.stringify({ id: "order-1", orderNumber: "IPL-1" }),
        {
          status: 201,
          headers: { "Content-Type": "application/json" },
        },
      ),
    );
    vi.stubGlobal("fetch", fetchMock);

    await checkout({
      addressId: "address-1",
      idempotencyKey: "fixed-checkout-key",
    });

    const [url, options] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toContain("/api/v1/orders/checkout");
    expect(new Headers(options.headers).get("Idempotency-Key")).toBe("fixed-checkout-key");
    expect(JSON.parse(String(options.body)).idempotencyKey).toBe("fixed-checkout-key");
  });

  it("loads active shipping rates for checkout", async () => {
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(
        JSON.stringify([{ stateCode: "TS", shippingCharge: 99 }]),
        { status: 200, headers: { "Content-Type": "application/json" } },
      ),
    );
    vi.stubGlobal("fetch", fetchMock);

    await getShippingRates();

    expect(fetchMock.mock.calls[0][0]).toContain(
      "/api/v1/shipping-rates?activeOnly=true",
    );
  });
});
