import { useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import {
  Box,
  Button,
  Chip,
  Container,
  Divider,
  IconButton,
  Snackbar,
  Stack,
  Typography,
} from "@mui/material";
import AddRoundedIcon from "@mui/icons-material/AddRounded";
import RemoveRoundedIcon from "@mui/icons-material/RemoveRounded";
import ShoppingBagOutlinedIcon from "@mui/icons-material/ShoppingBagOutlined";
import ArrowBackRoundedIcon from "@mui/icons-material/ArrowBackRounded";

import ProductImage from "../../components/common/ProductImage";
import { useCart } from "../cart/CartContext";
import { useCatalogue } from "../shop/useCatalogue";

import { useLocation } from "react-router-dom";
import { useAuth } from "../auth/AuthContext";

function formatPrice(price: number) {
  return `₹${price.toLocaleString("en-IN")}`;
}

export default function ProductDetailsPage() {
  const { productId } = useParams<{ productId: string }>();
  const navigate = useNavigate();
  const location = useLocation();
  const { isAuthenticated } = useAuth();
  const { addItem } = useCart();
  const { data, isLoading, isError, error, refetch } = useCatalogue();

  const product = data?.products.find((item) => item.id === productId);

  const [selectedVariantId, setSelectedVariantId] = useState("");
  const [snackbarMessage, setSnackbarMessage] = useState("");
  const [variantError, setVariantError] = useState("");
  const [quantity, setQuantity] = useState(1);
  const [snackbarOpen, setSnackbarOpen] = useState(false);

  if (isLoading) {
    return (
      <Container maxWidth="lg" sx={{ py: 10 }}>
        <Typography>Loading product details...</Typography>
      </Container>
    );
  }

  if (isError) {
    return (
      <Container maxWidth="lg" sx={{ py: 10, textAlign: "center" }}>
        <Typography variant="h5" sx={{ fontWeight: 900, mb: 2 }}>
          Unable to load product details
        </Typography>
        <Typography sx={{ color: "#788397", mb: 3 }}>
          {error instanceof Error
            ? error.message
            : "The product is temporarily unavailable. Please try again."}
        </Typography>
        <Button onClick={() => refetch()}>Retry</Button>
      </Container>
    );
  }

  if (!product) {
    return (
      <Container maxWidth="lg" sx={{ py: 10, textAlign: "center" }}>
        <Typography variant="h4" sx={{ fontWeight: 900, mb: 1 }}>
          Product not found
        </Typography>
        <Typography sx={{ color: "#788397", mb: 3 }}>
          This product may no longer be available.
        </Typography>
        <Button variant="contained" onClick={() => navigate("/shop")} sx={{ backgroundColor: "#D92127" }}>
          Back to shop
        </Button>
      </Container>
    );
  }

  const selectedVariant =
    product.variants.find((variant) => variant.id === selectedVariantId);

  const isJersey = product.category === "Jerseys";

  const handleAddToCart = async () => {
    if (!selectedVariant) {
      setVariantError(isJersey ? "Please select a size" : "Please select a variant");
      return;
    }

    if (!isAuthenticated) {
      navigate(`/login?returnTo=${encodeURIComponent(location.pathname)}`);
      return;
    }

    if (selectedVariant.editionSize != null && quantity > 1) {
      setSnackbarMessage("Limited-edition items are limited to 1 per cart. Please reduce the quantity to 1.");
      setSnackbarOpen(true);
      return;
    }

    try {
      await addItem(product, selectedVariant.id, quantity);
      setSnackbarMessage(`${product.name} added to cart`);
    } catch (error) {
      setSnackbarMessage(
        error instanceof Error ? error.message : "Unable to add item to cart.",
      );
    }

    setSnackbarOpen(true);
  };

  return (
    <Box sx={{ backgroundColor: "#F6F7F9", minHeight: "70vh" }}>
      <Container maxWidth="lg" sx={{ py: { xs: 3, md: 5 } }}>
        <Button startIcon={<ArrowBackRoundedIcon />} onClick={() => navigate("/shop")} sx={{ mb: 3, color: "#596579", textTransform: "none", fontWeight: 700 }}>
          Back to shop
        </Button>

        <Box sx={{ display: "grid", gridTemplateColumns: { xs: "1fr", md: "1.05fr 0.95fr" }, gap: { xs: 3, md: 6 }, alignItems: "start" }}>
          <Box sx={{ height: { xs: 330, md: 520 }, borderRadius: 4, background: "linear-gradient(145deg, #F0F2F6 0%, #E3E7EE 100%)", display: "flex", alignItems: "center", justifyContent: "center", overflow: "hidden" }}>
            <ProductImage
              imageUrl={product.imageUrl}
              alt={product.name}
              category={product.category}
              franchiseCode={product.franchiseCode}
              color={product.color}
            />
          </Box>

          <Box sx={{ py: { md: 2 } }}>
            <Stack direction="row" spacing={1} sx={{ mb: 2 }}>
              <Chip label={product.category} size="small" sx={{ backgroundColor: "#FFFFFF", fontWeight: 700, color: "#596579" }} />
              {product.tag && <Chip label={product.tag} size="small" sx={{ backgroundColor: "#FFF0F0", color: "#C51F26", fontWeight: 800 }} />}
            </Stack>

            <Typography sx={{ color: "#7B8495", fontSize: 13, fontWeight: 600, mb: 1 }}>
              {product.franchise}
            </Typography>

            <Typography component="h1" sx={{ color: "#111827", fontSize: { xs: 28, md: 38 }, fontWeight: 900, letterSpacing: -1.2, lineHeight: 1.15 }}>
              {product.name}
            </Typography>

            <Typography sx={{ mt: 2, fontSize: 28, fontWeight: 900, color: "#111827" }}>
              {formatPrice(product.price)}
            </Typography>
            <Typography sx={{ color: "#8992A2", fontSize: 12, mt: 0.5 }}>
              Inclusive of all listed taxes
            </Typography>

            <Divider sx={{ my: 3, borderColor: "#E5E8EE" }} />

            <Box sx={{ mb: 3 }}>
              <Typography sx={{ fontSize: 13, fontWeight: 800, mb: 1.5 }}>
                {isJersey ? "Select size" : "Select variant"}
                <Typography component="span" sx={{ color: "#D92127", ml: 0.5 }}>*</Typography>
              </Typography>
              <Stack direction="row" spacing={1} sx={{ flexWrap: "wrap", gap: 1, mb: variantError ? 1 : 0 }}>
                {product.variants.map((variant) => (
                  <Button
                    key={variant.id}
                    variant={selectedVariantId === variant.id ? "contained" : "outlined"}
                    onClick={() => {
                      setSelectedVariantId(variant.id);
                      setVariantError("");
                    }}
                    sx={{
                      minWidth: 48,
                      borderRadius: 2,
                      fontWeight: 800,
                      borderColor: selectedVariantId === variant.id ? "#D92127" : "#D8DDE5",
                      backgroundColor: selectedVariantId === variant.id ? "#D92127" : "#FFFFFF",
                      color: selectedVariantId === variant.id ? "#FFFFFF" : "#283244",
                      "&:hover": {
                        borderColor: "#D92127",
                        backgroundColor: selectedVariantId === variant.id ? "#B91C1C" : "#FFF5F5",
                      },
                    }}
                  >
                    {variant.size}
                  </Button>
                ))}
              </Stack>
              {variantError && (
                <Typography sx={{ fontSize: 12, color: "#D92127", fontWeight: 600, mt: 1 }}>
                  {variantError}
                </Typography>
              )}
            </Box>

            <Typography sx={{ fontSize: 13, fontWeight: 800, mb: 1.5 }}>Quantity</Typography>

            <Stack direction="row" spacing={1} sx={{ alignItems: "center", mb: 3 }}>
              <IconButton aria-label="Decrease quantity" disabled={quantity <= 1} onClick={() => setQuantity((current) => Math.max(1, current - 1))} sx={{ border: "1px solid #D8DDE5", borderRadius: 2, backgroundColor: "#FFFFFF" }}>
                <RemoveRoundedIcon fontSize="small" />
              </IconButton>
              <Typography sx={{ minWidth: 36, textAlign: "center", fontWeight: 800, fontSize: 16 }}>
                {quantity}
              </Typography>
              <IconButton aria-label="Increase quantity" disabled={quantity >= 10} onClick={() => setQuantity((current) => Math.min(10, current + 1))} sx={{ border: "1px solid #D8DDE5", borderRadius: 2, backgroundColor: "#FFFFFF" }}>
                <AddRoundedIcon fontSize="small" />
              </IconButton>
              <Typography sx={{ color: "#8992A2", fontSize: 11, ml: 1 }}>
                Maximum 10 per selection
              </Typography>
            </Stack>

            <Button
              fullWidth
              variant="contained"
              size="large"
              startIcon={<ShoppingBagOutlinedIcon />}
              onClick={handleAddToCart}
              sx={{ py: 1.6, borderRadius: 2, backgroundColor: "#D92127", fontWeight: 900, textTransform: "none", "&:hover": { backgroundColor: "#B91C1C" } }}
            >
              Add to cart · {formatPrice(product.price * quantity)}
            </Button>

            <Stack spacing={1.2} sx={{ mt: 3 }}>
              <Typography sx={{ fontSize: 13, fontWeight: 800 }}>Product details</Typography>
              <Typography sx={{ fontSize: 13, color: "#788397", lineHeight: 1.8 }}>
                {product.description || `${product.name} from ${product.franchise}. A merchandise item for supporters of your favourite team.`}
              </Typography>
              <Typography sx={{ fontSize: 12, color: "#788397" }}>Category: {product.category}</Typography>
              <Typography sx={{ fontSize: 12, color: "#788397" }}>SKU: {selectedVariant?.sku ?? "—"}</Typography>
              <Typography sx={{ fontSize: 12, color: "#788397" }}>Product code: {product.id}</Typography>
            </Stack>
          </Box>
        </Box>
      </Container>

      <Snackbar
        open={snackbarOpen}
        autoHideDuration={2500}
        onClose={() => setSnackbarOpen(false)}
        message={snackbarMessage}
      />
    </Box>
  );
}
