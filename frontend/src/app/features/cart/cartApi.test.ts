import { afterEach, describe, expect, it, vi } from "vitest";

import { addCartItem } from "./cartApi";

describe("cartApi", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    localStorage.clear();
  });

  it("uses the v1 mutation route and sends idempotency and ETag headers", async () => {
    localStorage.setItem("ipl_merch_access_token", "test-token");
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(
        JSON.stringify({ message: "Added", etag: "\"new-etag\"" }),
        {
          status: 200,
          headers: { "Content-Type": "application/json" },
        },
      ),
    );
    vi.stubGlobal("fetch", fetchMock);

    await addCartItem(
      {
        franchiseId: "franchise-1",
        productId: "product-1",
        variantId: "variant-1",
        quantity: 2,
      },
      "\"old-etag\"",
    );

    const [url, options] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toContain("/api/v1/cart/items");
    expect(new Headers(options.headers).get("If-Match")).toBe("\"old-etag\"");
    expect(new Headers(options.headers).get("If-None-Match")).toBeNull();
    expect(new Headers(options.headers).get("Idempotency-Key")).toBeTruthy();
  });

  it("uses If-None-Match when adding the first item to a new cart", async () => {
    localStorage.setItem("ipl_merch_access_token", "test-token");
    const fetchMock = vi.fn().mockResolvedValue(
      new Response(
        JSON.stringify({ message: "Added", etag: "\"new-etag\"" }),
        {
          status: 200,
          headers: { "Content-Type": "application/json" },
        },
      ),
    );
    vi.stubGlobal("fetch", fetchMock);

    await addCartItem({
      franchiseId: "franchise-1",
      productId: "product-1",
      variantId: "variant-1",
      quantity: 1,
    });

    const [, options] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(new Headers(options.headers).get("If-None-Match")).toBe("*");
    expect(new Headers(options.headers).get("If-Match")).toBeNull();
  });

  it("reloads and retries once with the current ETag after a cart conflict", async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            title: "Cart was modified",
            status: 412,
            detail: "The cart ETag is stale.",
          }),
          { status: 412, headers: { "Content-Type": "application/problem+json" } },
        ),
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            id: "cart-1",
            customerId: "customer-1",
            items: [],
            totalQuantity: 0,
            totalAmount: 0,
            createdAtUtc: "2025-01-01T00:00:00Z",
            updatedAtUtc: "2025-01-01T00:00:00Z",
            etag: "\"current-etag\"",
          }),
          { status: 200, headers: { "Content-Type": "application/json" } },
        ),
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({ message: "Added", etag: "\"next-etag\"" }),
          { status: 200, headers: { "Content-Type": "application/json" } },
        ),
      );
    vi.stubGlobal("fetch", fetchMock);

    await addCartItem(
      {
        franchiseId: "franchise-1",
        productId: "product-1",
        variantId: "variant-1",
        quantity: 1,
      },
      "\"stale-etag\"",
    );

    const [, firstRequest] = fetchMock.mock.calls[0] as [string, RequestInit];
    const [retryUrl, retryRequest] = fetchMock.mock.calls[2] as [string, RequestInit];
    expect(fetchMock).toHaveBeenCalledTimes(3);
    expect(fetchMock.mock.calls[1][0]).toContain("/api/v1/cart");
    expect(retryUrl).toContain("/api/v1/cart/items");
    expect(new Headers(firstRequest.headers).get("If-Match")).toBe("\"stale-etag\"");
    expect(new Headers(retryRequest.headers).get("If-Match")).toBe("\"current-etag\"");
    expect(new Headers(retryRequest.headers).get("Idempotency-Key"))
      .toBe(new Headers(firstRequest.headers).get("Idempotency-Key"));
  });
});
