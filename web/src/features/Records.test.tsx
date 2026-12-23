// @vitest-environment jsdom
import { it, expect } from "vitest";
import { render, screen } from "@testing-library/react";
import { Grid, total, productSchema } from "./Records";
import { manager } from "../services/api";
it("calculates order tax and discount", () =>
  expect(total([{ productId: 1, price: 100, quantity: 2 }], 18, 5)).toBe(213));
it("rejects negative quantities", () =>
  expect(
    productSchema.isValidSync({
      name: "Lamp",
      sku: "L",
      price: 12,
      cost: 8,
      reorder: 2,
      stock: -1,
    }),
  ).toBe(false));
it("restricts inventory actions", () => {
  expect(manager("Staff")).toBe(false);
  expect(manager("Manager")).toBe(true);
});
it("renders product names", () => {
  render(<Grid rows={[{ name: "Monitor" }]} />);
  expect(screen.getByText("Monitor")).toBeTruthy();
});
it("handles empty pages", () => {
  render(<Grid rows={[]} />);
  expect(screen.getByText("No matching records")).toBeTruthy();
});
