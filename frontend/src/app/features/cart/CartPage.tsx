import { useState } from "react";
import { useNavigate } from "react-router-dom";
import {
  Alert,
  Box,
  Button,
  Container,
  IconButton,
  Snackbar,
  Stack,
  Typography,
} from "@mui/material";
import DeleteOutlineRoundedIcon from "@mui/icons-material/DeleteOutlineRounded";
import AddRoundedIcon from "@mui/icons-material/AddRounded";
import RemoveRoundedIcon from "@mui/icons-material/RemoveRounded";

import ProductImage from "../../components/common/ProductImage";
import { useCart } from "./CartContext";
import { useAuth } from "../auth/AuthContext";

function formatPrice(price: number) {
  return `₹${price.toLocaleString("en-IN")}`;
}

export default function CartPage() {
  const navigate = useNavigate();
  const { isAuthenticated } = useAuth();

  const {
    items,
    itemCount,
    subtotal,
    isLoading,
    error,
    updateQuantity,
    removeItem,
  } = useCart();

  const [actionError, setActionError] = useState("");

  const handleCartAction = async (action: () => Promise<void>) => {
    setActionError("");

    try {
      await action();
    } catch (err) {
      setActionError(
        err instanceof Error ? err.message : "Unable to update your cart.",
      );
    }
  };

  if (!isAuthenticated) {
    return (
      <Box sx={{ backgroundColor: "#F6F7F9", minHeight: "70vh" }}>
        <Container maxWidth="lg" sx={{ py: 10, textAlign: "center" }}>
          <Typography sx={{ fontSize: 25, fontWeight: 900, mb: 1 }}>
            Sign in to view your shopping bag
          </Typography>
          <Typography sx={{ color: "#788397", mb: 3 }}>
            Your cart is linked to your customer account.
          </Typography>
          <Button
            variant="contained"
            onClick={() => navigate("/login?returnTo=%2Fcart")}
            sx={{ backgroundColor: "#D92127", fontWeight: 800 }}
          >
            Sign in
          </Button>
        </Container>
      </Box>
    );
  }

  return (
    <Box sx={{ backgroundColor: "#F6F7F9", minHeight: "70vh" }}>
      <Container maxWidth="lg" sx={{ py: { xs: 4, md: 6 } }}>
        <Typography
          component="h1"
          sx={{
            fontSize: { xs: 30, md: 38 },
            fontWeight: 900,
            letterSpacing: -1,
            color: "#111827",
            mb: 1,
          }}
        >
          Your shopping bag
        </Typography>

        <Typography sx={{ color: "#788397", fontSize: 14, mb: 4 }}>
          {itemCount} {itemCount === 1 ? "item" : "items"} in your cart
        </Typography>

        {error && (
          <Alert severity="error" sx={{ mb: 3 }}>
            {error}
          </Alert>
        )}

        {isLoading ? (
          <Typography sx={{ py: 5 }}>Loading your cart...</Typography>
        ) : items.length === 0 ? (
          <Box
            sx={{
              backgroundColor: "#FFFFFF",
              border: "1px solid #EAECF0",
              borderRadius: 3,
              p: { xs: 4, md: 7 },
              textAlign: "center",
            }}
          >
            <Typography sx={{ fontSize: 21, fontWeight: 900, mb: 1 }}>
              Your cart is empty
            </Typography>
            <Typography sx={{ color: "#788397", mb: 3, fontSize: 14 }}>
              Find your team's merchandise and add something you love.
            </Typography>
            <Button
              variant="contained"
              onClick={() => navigate("/shop")}
              sx={{
                backgroundColor: "#D92127",
                textTransform: "none",
                fontWeight: 800,
                "&:hover": { backgroundColor: "#B91C1C" },
              }}
            >
              Explore merchandise
            </Button>
          </Box>
        ) : (
          <Box
            sx={{
              display: "grid",
              gridTemplateColumns: { xs: "1fr", md: "1fr 320px" },
              gap: 3,
              alignItems: "start",
            }}
          >
            <Stack spacing={2}>
              {items.map((item) => (
                <Box
                  key={item.variantId}
                  sx={{
                    display: "grid",
                    gridTemplateColumns: { xs: "100px 1fr", sm: "130px 1fr" },
                    gap: 2,
                    p: 2,
                    borderRadius: 3,
                    backgroundColor: "#FFFFFF",
                    border: "1px solid #EAECF0",
                  }}
                >
                  <Box
                    sx={{
                      height: { xs: 120, sm: 150 },
                      borderRadius: 2,
                      backgroundColor: "#EEF0F4",
                      display: "flex",
                      alignItems: "center",
                      justifyContent: "center",
                      overflow: "hidden",
                    }}
                  >
                    {item.product ? (
                      <ProductImage
                        imageUrl={item.product.imageUrl}
                        alt={item.product.name}
                        category={item.product.category}
                        franchiseCode={item.product.franchiseCode}
                        color={item.product.color}
                      />
                    ) : (
                      <Typography sx={{ color: "#788397" }}>
                        IPL
                      </Typography>
                    )}
                  </Box>

                  <Box sx={{ minWidth: 0 }}>
                    <Stack
                      direction="row"
                      sx={{ justifyContent: "space-between", gap: 1 }}
                    >
                      <Box sx={{ minWidth: 0 }}>
                        <Typography sx={{ fontSize: 11, color: "#788397" }}>
                          {item.product?.franchise ?? "IPL Merchandise"}
                        </Typography>
                        <Typography sx={{ fontSize: 14, fontWeight: 900, mt: 0.5 }}>
                          {item.product?.name ?? "Unavailable product"}
                        </Typography>
                        <Typography sx={{ fontSize: 12, color: "#788397", mt: 0.5 }}>
                          Variant: {item.size}
                        </Typography>
                        <Typography sx={{ fontSize: 12, color: "#788397", mt: 0.5 }}>
                          Unit price: {formatPrice(item.unitPrice)}
                        </Typography>
                      </Box>

                      <IconButton
                        aria-label="Remove item"
                        size="small"
                        onClick={() =>
                          void handleCartAction(() => removeItem(item.variantId))
                        }
                        sx={{ color: "#B91C1C", alignSelf: "flex-start" }}
                      >
                        <DeleteOutlineRoundedIcon />
                      </IconButton>
                    </Stack>

                    <Stack
                      direction="row"
                      sx={{
                        justifyContent: "space-between",
                        alignItems: "center",
                        mt: 2,
                        gap: 1,
                        flexWrap: "wrap",
                      }}
                    >
                      <Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
                        <IconButton
                          size="small"
                          aria-label="Decrease item quantity"
                          disabled={item.quantity <= 1}
                          onClick={() =>
                            void handleCartAction(() =>
                              updateQuantity(item.variantId, item.quantity - 1),
                            )
                          }
                          sx={{ border: "1px solid #D8DDE5" }}
                        >
                          <RemoveRoundedIcon fontSize="small" />
                        </IconButton>

                        <Typography sx={{ fontSize: 13, fontWeight: 800 }}>
                          {item.quantity}
                        </Typography>

                        <IconButton
                          size="small"
                          aria-label="Increase item quantity"
                          disabled={item.quantity >= 10}
                          onClick={() => {
                            const variant = item.product?.variants.find(
                              (candidate) => candidate.id === item.variantId,
                            );
                            if (variant?.editionSize != null) {
                              setActionError("Limited-edition items are limited to 1 per cart. You can only keep one of this item in your cart.");
                              return;
                            }
                            void handleCartAction(() =>
                              updateQuantity(item.variantId, item.quantity + 1),
                            );
                          }}

                          sx={{ border: "1px solid #D8DDE5" }}
                        >
                          <AddRoundedIcon fontSize="small" />
                        </IconButton>
                      </Stack>

                      <Typography sx={{ fontSize: 15, fontWeight: 900 }}>
                        {formatPrice(item.totalPrice)}
                      </Typography>
                    </Stack>
                  </Box>
                </Box>
              ))}
            </Stack>

            <Box
              sx={{
                p: 3,
                borderRadius: 3,
                backgroundColor: "#FFFFFF",
                border: "1px solid #EAECF0",
              }}
            >
              <Typography sx={{ fontSize: 18, fontWeight: 900, mb: 2 }}>
                Order summary
              </Typography>

              <Stack direction="row" sx={{ justifyContent: "space-between", mb: 1 }}>
                <Typography sx={{ color: "#788397", fontSize: 13 }}>
                  Subtotal
                </Typography>
                <Typography sx={{ fontSize: 14, fontWeight: 800 }}>
                  {formatPrice(subtotal)}
                </Typography>
              </Stack>

              <Stack direction="row" sx={{ justifyContent: "space-between", mb: 2 }}>
                <Typography sx={{ color: "#788397", fontSize: 13 }}>
                  Shipping
                </Typography>
                <Typography sx={{ color: "#788397", fontSize: 12 }}>
                  Calculated at checkout
                </Typography>
              </Stack>

              <Box sx={{ borderTop: "1px solid #EAECF0", pt: 2, mb: 2 }}>
                <Stack direction="row" sx={{ justifyContent: "space-between" }}>
                  <Typography sx={{ fontWeight: 900 }}>Subtotal</Typography>
                  <Typography sx={{ fontWeight: 900, fontSize: 18 }}>
                    {formatPrice(subtotal)}
                  </Typography>
                </Stack>
              </Box>

              <Button
                fullWidth
                variant="contained"
                onClick={() => navigate("/checkout")}
                sx={{
                  py: 1.3,
                  backgroundColor: "#D92127",
                  fontWeight: 800,
                  textTransform: "none",
                  "&:hover": { backgroundColor: "#B91C1C" },
                }}
              >
                Proceed to checkout
              </Button>

            </Box>
          </Box>
        )}
      </Container>
      <Snackbar
        open={Boolean(actionError)}
        autoHideDuration={4000}
        onClose={() => setActionError("")}
        anchorOrigin={{ vertical: "bottom", horizontal: "center" }}
      >
        <Alert severity="error" onClose={() => setActionError("")}>
          {actionError}
        </Alert>
      </Snackbar>
    </Box>
  );
}
