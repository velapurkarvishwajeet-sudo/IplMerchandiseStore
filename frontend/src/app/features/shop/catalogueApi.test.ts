import { afterEach, describe, expect, it, vi } from "vitest";

import { getProducts } from "./catalogueApi";

describe("catalogueApi", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    localStorage.clear();
  });

  it("loads every page of the v1 products listing", async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            items: [{ id: "product-1" }],
            continuationToken: "next-page",
          }),
          { status: 200 },
        ),
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            items: [{ id: "product-2" }],
            continuationToken: null,
          }),
          { status: 200 },
        ),
      );
    vi.stubGlobal("fetch", fetchMock);

    const products = await getProducts();

    expect(products.map((product) => product.id)).toEqual([
      "product-1",
      "product-2",
    ]);
    expect(fetchMock).toHaveBeenCalledTimes(2);
    expect(String(fetchMock.mock.calls[1][0])).toContain(
      "continuationToken=next-page",
    );
  });

  it("reports an invalid response shape instead of silently returning no products", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(JSON.stringify({ products: [] }), { status: 200 }),
      ),
    );

    await expect(getProducts()).rejects.toThrow(
      "The catalogue API returned an invalid products response.",
    );
  });
});
