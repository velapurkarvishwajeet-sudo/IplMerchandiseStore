import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { Alert, Box, Button, Container, Divider, Stack, Typography } from "@mui/material";
import ArrowBackRoundedIcon from "@mui/icons-material/ArrowBackRounded";

import { cancelOrder, getOrder } from "./orderApi";
import type { Order } from "./orderApi";
import OrderStatusChip from "./OrderStatusChip";

function formatPrice(price: number) {
  return `₹${price.toLocaleString("en-IN")}`;
}

export default function OrderDetailsPage() {
  const { orderId } = useParams<{ orderId: string }>();
  const [order, setOrder] = useState<Order | null>(null);
  const [error, setError] = useState("");
  const [cancelling, setCancelling] = useState(false);

  useEffect(() => {
    if (!orderId) return;
    getOrder(orderId)
      .then(setOrder)
      .catch((loadError) => setError(loadError instanceof Error ? loadError.message : "Unable to load order."));
  }, [orderId]);

  const handleCancel = async () => {
    if (!orderId) return;
    setCancelling(true);
    setError("");
    try {
      await cancelOrder(orderId);
      const updated = await getOrder(orderId);
      setOrder(updated);
    } catch (cancelError) {
      setError(cancelError instanceof Error ? cancelError.message : "Unable to cancel order.");
    } finally {
      setCancelling(false);
    }
  };

  return (
    <Box sx={{ backgroundColor: "#F6F7F9", minHeight: "70vh" }}>
      <Container maxWidth="md" sx={{ py: { xs: 4, md: 6 } }}>
        {error && <Alert severity="error">{error}</Alert>}
        {!order && !error && <Typography>Loading order...</Typography>}
        {order && (
          <>
            <Stack
              direction={{ xs: "column-reverse", sm: "row" }}
              sx={{ alignItems: { xs: "flex-start", sm: "center" }, justifyContent: "space-between", gap: 1.5, mb: 3 }}
            >
              <Typography
                component="h1"
                sx={{
                  minWidth: 0,
                  maxWidth: "100%",
                  overflow: "hidden",
                  color: "#111827",
                  fontSize: "clamp(9px, 1.6vw, 22px)",
                  lineHeight: 1.3,
                  fontWeight: 900,
                  letterSpacing: "-0.025em",
                  whiteSpace: "nowrap",
                  textOverflow: "ellipsis",
                }}
              >
                {order.orderNumber}
              </Typography>
              <OrderStatusChip status={order.status} />
            </Stack>
            <Box sx={{ p: 3, borderRadius: 3, backgroundColor: "#FFFFFF", border: "1px solid #EAECF0" }}>
              <Typography sx={{ fontSize: 18, fontWeight: 900, mb: 2 }}>Items</Typography>
              <Stack spacing={1}>
                {order.items.map((item) => (
                  <Stack key={item.id} direction="row" sx={{ alignItems: "flex-start", justifyContent: "space-between", gap: 2 }}>
                    <Typography sx={{ minWidth: 0, fontSize: 13, lineHeight: 1.5, overflowWrap: "anywhere" }}>
                      {item.productName} × {item.quantity}
                    </Typography>
                    <Typography sx={{ flexShrink: 0, fontSize: 13, lineHeight: 1.5, fontWeight: 800 }}>
                      {formatPrice(item.totalPrice)}
                    </Typography>
                  </Stack>
                ))}
              </Stack>
              <Divider sx={{ my: 2 }} />
              <Typography sx={{ fontSize: 13, lineHeight: 1.6, color: "#788397", overflowWrap: "anywhere" }}>
                Deliver to {order.shippingAddress.addressLine1}, {order.shippingAddress.city}, {order.shippingAddress.stateCode} {order.shippingAddress.postalCode}
              </Typography>
              <Stack direction="row" sx={{ justifyContent: "space-between", mt: 2 }}>
                <Typography sx={{ color: "#788397", fontSize: 13 }}>Shipping</Typography>
                <Typography sx={{ fontSize: 13, fontWeight: 800 }}>{formatPrice(order.shippingCharge)}</Typography>
              </Stack>
              <Stack direction="row" sx={{ justifyContent: "space-between", mt: 2 }}>
                <Typography sx={{ fontWeight: 900 }}>Grand total</Typography>
                <Typography sx={{ fontWeight: 900, fontSize: 18 }}>{formatPrice(order.grandTotal)}</Typography>
              </Stack>
              {order.status === 0 || order.status === 1 ? (
                <Button
                  variant="outlined"
                  color="error"
                  disabled={cancelling}
                  onClick={() => void handleCancel()}
                  sx={{ mt: 2 }}
                >
                  {cancelling ? "Cancelling..." : "Cancel order"}
                </Button>
              ) : null}
            </Box>
            <Button
              component={Link}
              to="/orders"
              startIcon={<ArrowBackRoundedIcon />}
              sx={{ mt: 3, color: "#D92127", fontWeight: 800, textTransform: "none" }}
            >
              Back to orders
            </Button>
          </>
        )}
      </Container>
    </Box>
  );
}
