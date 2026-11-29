import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

import ProductImage from "./ProductImage";

afterEach(cleanup);

describe("ProductImage", () => {
  it("shows a franchise-colored category icon when the product image fails", () => {
    render(
      <ProductImage
        imageUrl="/missing-csk-jersey.jpg"
        alt="CSK jersey"
        category="Jerseys"
        franchiseCode="CSK"
        color="#F9C80E"
      />,
    );

    fireEvent.error(screen.getByRole("img", { name: "CSK jersey" }));

    expect(
      screen.getByRole("img", { name: "CSK jersey image unavailable" }),
    ).toBeTruthy();
    expect(screen.getByTestId("product-fallback-icon-jerseys")).toBeTruthy();
    expect(screen.getByText("CSK")).toBeTruthy();
  });
});
