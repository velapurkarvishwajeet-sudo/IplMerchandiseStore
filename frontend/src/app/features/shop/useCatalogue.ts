import { useQuery } from "@tanstack/react-query";
import {
  getFranchises,
  getProducts,
} from "./catalogueApi";
import {
  mapFranchise,
  mapProduct,
} from "./shopData";

export function useCatalogue() {
  return useQuery({
    queryKey: ["catalogue"],
    queryFn: async () => {
      const [apiFranchises, apiProducts] = await Promise.all([
        getFranchises(),
        getProducts(),
      ]);

      const franchises = apiFranchises
        .filter((franchise) => franchise.isActive)
        .map(mapFranchise);

      const franchiseMap = new Map(
        franchises.map((franchise) => [franchise.id, franchise]),
      );

      const products = apiProducts
        .filter((product) => product.isActive)
        .filter((product) => product.variants.some((variant) => variant.isActive))
        .filter((product) => franchiseMap.has(product.franchiseId))
        .map((product) =>
          mapProduct(product, franchiseMap.get(product.franchiseId)!),
        );

      return {
        franchises,
        products,
        featuredProducts: products
          .filter((product) => product.category === "Jerseys")
          .slice(0, 4),
      };
    },
    staleTime: 5 * 60 * 1000,
  });
}