import { useMemo, useState } from "react";
import {
  Box,
  Button,
  Chip,
  Container,
  FormControl,
  InputAdornment,
  InputLabel,
  MenuItem,
  Select,
  Slider,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import type { SelectChangeEvent } from "@mui/material";
import { Link, useSearchParams } from "react-router-dom";

import ProductImage from "../../components/common/ProductImage";
import { useCatalogue } from "./useCatalogue";
import {
  priceRangeLimits,
  productCategories,
} from "./shopData";
import type { ShopProduct } from "./shopData";

type SortOption = "featured" | "newest" | "price-low" | "price-high";

const PAGE_SIZE = 8;

const sortOptions: { value: SortOption; label: string }[] = [
  { value: "featured", label: "Featured" },
  { value: "newest", label: "Newest" },
  { value: "price-low", label: "Price: Low to high" },
  { value: "price-high", label: "Price: High to low" },
];

function formatPrice(price: number) {
  return `₹${price.toLocaleString("en-IN")}`;
}

function ProductCard({ product }: { product: ShopProduct }) {
  return (
    <Box
      component={Link}
      to={`/products/${product.id}`}
      sx={{
        display: "block",
        minWidth: 0,
        overflow: "hidden",
        borderRadius: 3,
        backgroundColor: "#FFFFFF",
        border: "1px solid #EEF0F4",
        textDecoration: "none",
        color: "inherit",
        transition: "transform 180ms ease, box-shadow 180ms ease",
        "&:hover": {
          transform: "translateY(-4px)",
          boxShadow: "0 12px 30px rgba(15, 23, 42, 0.09)",
        },
        "&:focus-visible": {
          outline: "3px solid #D92127",
          outlineOffset: 3,
        },
      }}
    >
      <Box
        sx={{
          height: { xs: 190, sm: 215 },
          position: "relative",
          display: "flex",
          alignItems: "center",
          justifyContent: "center",
          overflow: "hidden",
          background: "linear-gradient(145deg, #F5F6F9 0%, #E9ECF2 100%)",
        }}
      >
        {product.tag && (
          <Chip
            label={product.tag}
            size="small"
            sx={{
              position: "absolute",
              top: 12,
              left: 12,
              zIndex: 1,
              height: 23,
              borderRadius: 1,
              backgroundColor: "#FFFFFF",
              color: "#B91C1C",
              fontSize: 10,
              fontWeight: 800,
            }}
          />
        )}

        <ProductImage
          imageUrl={product.imageUrl}
          alt={product.name}
          category={product.category}
          franchiseCode={product.franchiseCode}
          color={product.color}
        />
      </Box>

      <Box sx={{ p: 2 }}>
        <Typography sx={{ color: "#7B8495", fontSize: 11, mb: 0.5 }}>
          {product.franchise}
        </Typography>

        <Typography
          sx={{
            color: "#111827",
            fontSize: 14,
            fontWeight: 800,
            lineHeight: 1.4,
            minHeight: 40,
          }}
        >
          {product.name}
        </Typography>

        <Stack
          direction="row"
          sx={{ mt: 1.2, alignItems: "center", justifyContent: "space-between" }}
        >
          <Typography sx={{ color: "#111827", fontSize: 16, fontWeight: 900 }}>
            {formatPrice(product.price)}
          </Typography>

          <Typography sx={{ color: "#9AA2B1", fontSize: 10 }}>
            Inclusive of taxes
          </Typography>
        </Stack>
      </Box>
    </Box>
  );
}

export default function ShopPage() {
  const { data, isLoading, isError, error, refetch } = useCatalogue();
  const [searchParams, setSearchParams] = useSearchParams();

  const [search, setSearch] = useState("");
  const [selectedCategory, setSelectedCategory] = useState("All categories");
  const [priceRange, setPriceRange] = useState<number[]>([...priceRangeLimits]);
  const [sortBy, setSortBy] = useState<SortOption>("featured");
  const [visibleCount, setVisibleCount] = useState(PAGE_SIZE);

  const franchises = data?.franchises ?? [];
  const requestedFranchise = searchParams.get("franchiseId");
  const selectedFranchise =
    requestedFranchise &&
    franchises.some((franchise) => franchise.id === requestedFranchise)
      ? requestedFranchise
      : "all";
  const shopProducts = useMemo(() => data?.products ?? [], [data?.products]);

  const filteredProducts = useMemo(() => {
    const normalizedSearch = search.trim().toLowerCase();

    const filtered = shopProducts.filter((product) => {
      const matchesSearch =
        normalizedSearch.length === 0 ||
        product.name.toLowerCase().includes(normalizedSearch) ||
        product.franchise.toLowerCase().includes(normalizedSearch);

      const matchesFranchise =
        selectedFranchise === "all" ||
        product.franchiseId === selectedFranchise;

      const matchesCategory =
        selectedCategory === "All categories" ||
        product.category === selectedCategory;

      const matchesPrice =
        product.price >= priceRange[0] &&
        product.price <= priceRange[1];

      return matchesSearch && matchesFranchise && matchesCategory && matchesPrice;
    });

    return [...filtered].sort((a, b) => {
      switch (sortBy) {
        case "newest":
          return b.createdAt.localeCompare(a.createdAt);
        case "price-low":
          return a.price - b.price;
        case "price-high":
          return b.price - a.price;
        case "featured":
        default:
          return Number(b.isFeatured) - Number(a.isFeatured);
      }
    });
  }, [shopProducts, search, selectedFranchise, selectedCategory, priceRange, sortBy]);

  const visibleProducts = filteredProducts.slice(0, visibleCount);

  const hasActiveFilters =
    search.trim().length > 0 ||
    selectedFranchise !== "all" ||
    selectedCategory !== "All categories" ||
    priceRange[0] !== priceRangeLimits[0] ||
    priceRange[1] !== priceRangeLimits[1];

  const resetFilters = () => {
    setSearch("");
    setSearchParams(
      (currentParams) => {
        const nextParams = new URLSearchParams(currentParams);
        nextParams.delete("franchiseId");
        return nextParams;
      },
      { replace: true },
    );
    setSelectedCategory("All categories");
    setPriceRange([...priceRangeLimits]);
    setSortBy("featured");
    setVisibleCount(PAGE_SIZE);
  };

  const handleFranchiseChange = (event: SelectChangeEvent) => {
    setSearchParams(
      (currentParams) => {
        const nextParams = new URLSearchParams(currentParams);
        if (event.target.value === "all") {
          nextParams.delete("franchiseId");
        } else {
          nextParams.set("franchiseId", event.target.value);
        }
        return nextParams;
      },
      { replace: true },
    );
    setVisibleCount(PAGE_SIZE);
  };

  const handleCategoryChange = (event: SelectChangeEvent) => {
    setSelectedCategory(event.target.value);
    setVisibleCount(PAGE_SIZE);
  };

  const handleSortChange = (event: SelectChangeEvent) => {
    setSortBy(event.target.value as SortOption);
  };

  if (isLoading) {
    return (
      <Container maxWidth="lg" sx={{ py: 10 }}>
        <Typography>Loading merchandise catalogue...</Typography>
      </Container>
    );
  }

  if (isError) {
    return (
      <Container maxWidth="lg" sx={{ py: 10, textAlign: "center" }}>
        <Typography variant="h5" sx={{ fontWeight: 900, mb: 1 }}>
          Unable to load the catalogue
        </Typography>
        <Typography sx={{ color: "#788397", mb: 3 }}>
          {error instanceof Error ? error.message : "Please try again."}
        </Typography>
        <Button variant="contained" onClick={() => refetch()}>
          Retry
        </Button>
      </Container>
    );
  }

  return (
    <Box sx={{ backgroundColor: "#F6F7F9", minHeight: "70vh" }}>
      <Container maxWidth="lg" sx={{ py: { xs: 4, md: 6 } }}>
        <Box sx={{ mb: 4 }}>
          <Typography sx={{ color: "#D92127", fontSize: 10, fontWeight: 900, letterSpacing: 2, textTransform: "uppercase", mb: 1 }}>
            The merchandise collection
          </Typography>
          <Typography component="h1" sx={{ color: "#111827", fontSize: { xs: 30, md: 42 }, fontWeight: 900, letterSpacing: -1.5, lineHeight: 1.15 }}>
            Shop all merchandise
          </Typography>
          <Typography sx={{ color: "#788397", fontSize: 14, mt: 1 }}>
            Find your colours. Represent your team. Own every moment.
          </Typography>
        </Box>

        <Box sx={{ p: { xs: 2, md: 3 }, mb: 4, borderRadius: 3, backgroundColor: "#FFFFFF", border: "1px solid #EAECF0" }}>
          <Stack direction={{ xs: "column", md: "row" }} spacing={2} sx={{ alignItems: { xs: "stretch", md: "center" } }}>
            <TextField
              fullWidth
              size="small"
              placeholder="Search jerseys, products or franchises..."
              value={search}
              onChange={(event) => {
                setSearch(event.target.value);
                setVisibleCount(PAGE_SIZE);
              }}
              slotProps={{
                input: {
                  startAdornment: (
                    <InputAdornment position="start">
                      <Typography sx={{ color: "#8A93A3", fontSize: 18 }}>⌕</Typography>
                    </InputAdornment>
                  ),
                },
              }}
              sx={{ flex: 2, "& .MuiOutlinedInput-root": { borderRadius: 2, backgroundColor: "#FAFAFB" } }}
            />

            <FormControl size="small" fullWidth sx={{ flex: 1 }}>
              <InputLabel id="franchise-filter-label">Franchise</InputLabel>
              <Select labelId="franchise-filter-label" value={selectedFranchise} label="Franchise" onChange={handleFranchiseChange} sx={{ borderRadius: 2 }}>
                <MenuItem value="all">All franchises</MenuItem>
                {franchises.map((franchise) => (
                  <MenuItem key={franchise.id} value={franchise.id}>
                    {franchise.shortName} - {franchise.name}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <FormControl size="small" fullWidth sx={{ flex: 1 }}>
              <InputLabel id="category-filter-label">Category</InputLabel>
              <Select labelId="category-filter-label" value={selectedCategory} label="Category" onChange={handleCategoryChange} sx={{ borderRadius: 2 }}>
                {productCategories.map((category) => (
                  <MenuItem key={category} value={category}>{category}</MenuItem>
                ))}
              </Select>
            </FormControl>
          </Stack>

          <Box sx={{ mt: 3, display: "grid", gridTemplateColumns: { xs: "1fr", md: "minmax(220px, 1fr) auto" }, gap: 3, alignItems: "center" }}>
            <Box sx={{ maxWidth: { md: 420 } }}>
              <Stack direction="row" sx={{ justifyContent: "space-between", mb: 0.5 }}>
                <Typography sx={{ fontSize: 12, fontWeight: 800 }}>Price range</Typography>
                <Typography sx={{ fontSize: 12, color: "#788397" }}>
                  {formatPrice(priceRange[0])} – {formatPrice(priceRange[1])}
                </Typography>
              </Stack>
              <Slider
                value={priceRange}
                min={priceRangeLimits[0]}
                max={priceRangeLimits[1]}
                step={100}
                onChange={(_, value) => {
                  setPriceRange(value as number[]);
                  setVisibleCount(PAGE_SIZE);
                }}
                valueLabelDisplay="auto"
                valueLabelFormat={formatPrice}
                sx={{ color: "#D92127", py: 1, "& .MuiSlider-thumb": { width: 15, height: 15 } }}
              />
            </Box>

            <Stack direction="row" spacing={1.5} sx={{ alignItems: "center", justifyContent: { xs: "space-between", md: "flex-end" } }}>
              {hasActiveFilters && (
                <Button onClick={resetFilters} color="inherit" size="small" sx={{ textTransform: "none", fontWeight: 700, color: "#D92127" }}>
                  Clear filters
                </Button>
              )}
              <FormControl size="small" sx={{ minWidth: 185 }}>
                <InputLabel id="sort-products-label">Sort by</InputLabel>
                <Select labelId="sort-products-label" value={sortBy} label="Sort by" onChange={handleSortChange} sx={{ borderRadius: 2 }}>
                  {sortOptions.map((option) => (
                    <MenuItem key={option.value} value={option.value}>{option.label}</MenuItem>
                  ))}
                </Select>
              </FormControl>
            </Stack>
          </Box>
        </Box>

        <Stack direction="row" sx={{ justifyContent: "space-between", alignItems: "center", mb: 2.5, flexWrap: "wrap", gap: 1 }}>
          <Box>
            <Typography sx={{ color: "#111827", fontSize: 18, fontWeight: 900 }}>All products</Typography>
            <Typography sx={{ color: "#8992A2", fontSize: 12 }}>
              Showing {visibleProducts.length} of {filteredProducts.length} products
            </Typography>
          </Box>
        </Stack>

        {visibleProducts.length > 0 ? (
          <>
            <Box sx={{ display: "grid", gridTemplateColumns: { xs: "repeat(2, minmax(0, 1fr))", sm: "repeat(3, minmax(0, 1fr))", md: "repeat(4, minmax(0, 1fr))" }, gap: { xs: 1.5, sm: 2.5 } }}>
              {visibleProducts.map((product) => (
                <ProductCard key={product.id} product={product} />
              ))}
            </Box>

            {visibleCount < filteredProducts.length && (
              <Box sx={{ display: "flex", justifyContent: "center", mt: 5 }}>
                <Button variant="outlined" onClick={() => setVisibleCount((count) => count + PAGE_SIZE)} sx={{ px: 4, py: 1.2, borderRadius: 2, borderColor: "#D92127", color: "#D92127", fontWeight: 800, textTransform: "none", "&:hover": { borderColor: "#B91C1C", backgroundColor: "#FFF5F5" } }}>
                  Load more products
                </Button>
              </Box>
            )}
          </>
        ) : (
          <Box sx={{ py: 9, px: 2, textAlign: "center", borderRadius: 3, backgroundColor: "#FFFFFF", border: "1px solid #EAECF0" }}>
            <Typography sx={{ fontSize: 20, fontWeight: 900, mb: 1 }}>No products found</Typography>
            <Typography sx={{ color: "#788397", fontSize: 14, mb: 2 }}>Try changing your search or filters.</Typography>
            <Button variant="contained" onClick={resetFilters} sx={{ backgroundColor: "#D92127", textTransform: "none", fontWeight: 800, "&:hover": { backgroundColor: "#B91C1C" } }}>
              Clear all filters
            </Button>
          </Box>
        )}
      </Container>
    </Box>
  );
}