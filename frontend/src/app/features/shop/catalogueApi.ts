import { apiGet } from "../../services/api/apiClient";

export interface ApiFranchise {
  id: string;
  name: string;
  code: string;
  description: string;
  logoUrl?: string | null;
  isActive: boolean;
}

export interface ApiProductVariant {
  id: string;
  sku: string;
  size: string;
  editionSize?: number | null;
  isActive: boolean;
}

export interface ApiProduct {
  id: string;
  franchiseId: string;
  name: string;
  description: string;
  productType: string;
  variants: ApiProductVariant[];
  price: number;
  isActive: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
  imageUrl?: string | null;
}

export async function getFranchises(): Promise<ApiFranchise[]> {
  return apiGet<ApiFranchise[]>("/api/v1/Franchises?activeOnly=true");
}

export async function getProducts(): Promise<ApiProduct[]> {
  const products: ApiProduct[] = [];
  const seenTokens = new Set<string>();
  let continuationToken: string | null = null;

  do {
    const params = new URLSearchParams({
      activeOnly: "true",
      pageSize: "100",
    });
    if (continuationToken) {
      params.set("continuationToken", continuationToken);
    }

    const response = await apiGet<
      | ApiProduct[]
      | { items: ApiProduct[]; continuationToken?: string | null }
    >(`/api/v1/products?${params.toString()}`);

    if (Array.isArray(response)) {
      products.push(...response);
      break;
    }

    if (!response || !Array.isArray(response.items)) {
      throw new Error("The catalogue API returned an invalid products response.");
    }

    products.push(...response.items);
    continuationToken = response.continuationToken ?? null;

    if (continuationToken && seenTokens.has(continuationToken)) {
      throw new Error("The catalogue API returned a repeated continuation token.");
    }
    if (continuationToken) {
      seenTokens.add(continuationToken);
    }
  } while (continuationToken);

  return products;
}