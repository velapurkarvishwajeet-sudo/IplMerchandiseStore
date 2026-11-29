import { cleanup, render, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import HomePage from "./HomePage";

vi.mock("../shop/useCatalogue", () => ({
  useCatalogue: () => ({
    data: { franchises: [], featuredProducts: [], products: [] },
    isLoading: false,
    isError: false,
    error: null,
    refetch: vi.fn(),
  }),
}));

const scrollIntoView = vi.fn();
let originalScrollIntoView: PropertyDescriptor | undefined;

beforeEach(() => {
  originalScrollIntoView = Object.getOwnPropertyDescriptor(
    HTMLElement.prototype,
    "scrollIntoView",
  );
  Object.defineProperty(HTMLElement.prototype, "scrollIntoView", {
    configurable: true,
    value: scrollIntoView,
  });
});

afterEach(() => {
  cleanup();
  scrollIntoView.mockClear();
  if (originalScrollIntoView) {
    Object.defineProperty(
      HTMLElement.prototype,
      "scrollIntoView",
      originalScrollIntoView,
    );
  } else {
    Reflect.deleteProperty(HTMLElement.prototype, "scrollIntoView");
  }
});

describe("HomePage franchise navigation", () => {
  it("scrolls to the franchise section when opened with its URL hash", async () => {
    render(
      <MemoryRouter initialEntries={["/#franchises"]}>
        <HomePage />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(scrollIntoView).toHaveBeenCalledWith({
        behavior: "smooth",
        block: "start",
      });
    });
  });
});
