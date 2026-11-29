import type {
  ApiFranchise,
  ApiProduct,
  ApiProductVariant,
} from "./catalogueApi";

export interface Franchise {
  id: string;
  name: string;
  shortName: string;
  color: string;
  accentColor: string;
  logoUrl?: string | null;
}

export type ProductCategory =
  | "Jerseys"
  | "Caps"
  | "Scarves"
  | "Collectibles";

export interface ShopProduct {
  id: string;
  name: string;
  description: string;
  franchise: string;
  franchiseId: string;
  franchiseCode: string;
  category: ProductCategory;
  price: number;
  color: string;
  number: string;
  tag?: string;
  isNew: boolean;
  isFeatured: boolean;
  createdAt: string;
  imageUrl?: string | null;
  variants: ApiProductVariant[];
}

const franchiseVisuals: Record<
  string,
  { color: string; accentColor: string }
> = {
  CSK: { color: "#F9C80E", accentColor: "#172554" },
  KKR: { color: "#6D28D9", accentColor: "#FACC15" },
  MI: { color: "#1D4ED8", accentColor: "#FFFFFF" },
  RCB: { color: "#DC2626", accentColor: "#FACC15" },
};

export function mapFranchise(apiFranchise: ApiFranchise): Franchise {
  const visuals = franchiseVisuals[apiFranchise.code] ?? {
    color: "#475569",
    accentColor: "#FFFFFF",
  };

  return {
    id: apiFranchise.id,
    name: apiFranchise.name,
    shortName: apiFranchise.code,
    color: visuals.color,
    accentColor: visuals.accentColor,
    logoUrl: apiFranchise.logoUrl,
  };
}

function mapProductCategory(productType: string): ProductCategory {
  const normalized = productType.toLowerCase();

  if (normalized.includes("jersey")) return "Jerseys";
  if (normalized.includes("cap")) return "Caps";
  if (normalized.includes("scarf")) return "Scarves";

  return "Collectibles";
}

export function mapProduct(
  apiProduct: ApiProduct,
  franchise: Franchise,
): ShopProduct {
  const category = mapProductCategory(apiProduct.productType);

  return {
    id: apiProduct.id,
    name: apiProduct.name,
    description: apiProduct.description,
    franchise: franchise.name,
    franchiseId: franchise.id,
    franchiseCode: franchise.shortName,
    category,
    price: apiProduct.price,
    color: franchise.color,
    number:
      franchise.shortName === "CSK"
        ? "07"
        : franchise.shortName === "MI"
          ? "45"
          : franchise.shortName === "RCB"
            ? "18"
            : "12",
    tag: category === "Collectibles" ? "Limited edition" : undefined,
    isNew: false,
    isFeatured: category === "Jerseys",
    createdAt: apiProduct.createdAtUtc,
    imageUrl: apiProduct.imageUrl,
    variants: apiProduct.variants.filter((variant) => variant.isActive),
  };
}

export const productCategories = [
  "All categories",
  "Jerseys",
  "Caps",
  "Scarves",
  "Collectibles",
] as const;

export const priceRangeLimits = [0, 3000];