import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { Alert, Box, Button, Container, Stack, Typography } from "@mui/material";

import { useAuth } from "../auth/AuthContext";
import { getOrders } from "./orderApi";
import type { Order } from "./orderApi";
import OrderStatusChip from "./OrderStatusChip";

function formatPrice(price: number) {
  return `₹${price.toLocaleString("en-IN")}`;
}

export default function OrdersPage() {
  const { isAuthenticated } = useAuth();
  const [orders, setOrders] = useState<Order[]>([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const [continuationToken, setContinuationToken] = useState<string | null>(null);
  const [loadingMore, setLoadingMore] = useState(false);

  useEffect(() => {
    if (!isAuthenticated) {
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setLoading(false);
      return;
    }

    getOrders()
      .then((listing) => {
        setOrders(listing.items);
        setContinuationToken(listing.continuationToken);
      })
      .catch((loadError) => setError(loadError instanceof Error ? loadError.message : "Unable to load orders."))
      .finally(() => setLoading(false));
  }, [isAuthenticated]);

  const loadMore = async () => {
    if (!continuationToken) return;
    setLoadingMore(true);
    setError("");
    try {
      const listing = await getOrders(continuationToken);
      setOrders((current) => [...current, ...listing.items]);
      setContinuationToken(listing.continuationToken);
    } catch (loadError) {
      setError(loadError instanceof Error ? loadError.message : "Unable to load more orders.");
    } finally {
      setLoadingMore(false);
    }
  };

  if (!isAuthenticated) {
    return (
      <Container maxWidth="sm" sx={{ py: 10, textAlign: "center" }}>
        <Typography sx={{ fontSize: 24, fontWeight: 900, mb: 2 }}>Sign in to view orders</Typography>
        <Button component={Link} to="/login?returnTo=%2Forders" variant="contained" sx={{ backgroundColor: "#D92127" }}>Sign in</Button>
      </Container>
    );
  }

  return (
    <Box sx={{ backgroundColor: "#F6F7F9", minHeight: "70vh" }}>
      <Container maxWidth="lg" sx={{ py: { xs: 4, md: 6 } }}>
        <Typography component="h1" sx={{ fontSize: { xs: 30, md: 38 }, fontWeight: 900, mb: 4 }}>My orders</Typography>
        {error && <Alert severity="error" sx={{ mb: 3 }}>{error}</Alert>}
        {loading ? (
          <Typography>Loading orders...</Typography>
        ) : orders.length === 0 ? (
          <Box sx={{ p: 5, textAlign: "center", borderRadius: 3, backgroundColor: "#FFFFFF", border: "1px solid #EAECF0" }}>
            <Typography sx={{ fontSize: 20, fontWeight: 900, mb: 1 }}>No orders yet</Typography>
            <Button component={Link} to="/shop" variant="contained" sx={{ backgroundColor: "#D92127" }}>Explore merchandise</Button>
          </Box>
        ) : (
          <>
            <Stack spacing={2}>
              {orders.map((order) => (
                <Box
                  component={Link}
                  to={`/orders/${order.id}`}
                  key={order.id}
                  sx={{
                    display: "grid",
                    gridTemplateColumns: {
                      xs: "minmax(0, 1fr) auto",
                      sm: "minmax(0, 1fr) 140px 140px",
                    },
                    alignItems: "center",
                    columnGap: { xs: 1.5, sm: 2 },
                    rowGap: 1.25,
                    p: { xs: 2, sm: 3 },
                    borderRadius: 3,
                    backgroundColor: "#FFFFFF",
                    border: "1px solid #EAECF0",
                    textDecoration: "none",
                    color: "inherit",
                    transition: "border-color 150ms ease, box-shadow 150ms ease",
                    "&:hover": {
                      borderColor: "#D0D5DD",
                      boxShadow: "0 6px 18px rgba(17, 24, 39, 0.06)",
                    },
                  }}
                >
                  <Box sx={{ minWidth: 0 }}>
                    <Typography sx={{ fontSize: 14, fontWeight: 900, lineHeight: 1.4, overflowWrap: "anywhere" }}>
                      {order.orderNumber}
                    </Typography>
                    <Typography sx={{ fontSize: 12, lineHeight: 1.5, color: "#788397", mt: 0.25 }}>
                      {new Date(order.createdAtUtc).toLocaleDateString("en-IN")}
                    </Typography>
                  </Box>
                  <Box sx={{ gridColumn: { xs: "1", sm: "2" }, gridRow: { xs: "2", sm: "1" }, justifySelf: { xs: "start", sm: "center" } }}>
                    <OrderStatusChip status={order.status} />
                  </Box>
                  <Typography sx={{ gridColumn: { xs: "2", sm: "3" }, gridRow: "1", justifySelf: "end", fontSize: 16, fontWeight: 900, whiteSpace: "nowrap" }}>
                    {formatPrice(order.grandTotal)}
                  </Typography>
                </Box>
              ))}
            </Stack>
            {continuationToken && (
              <Box sx={{ display: "flex", justifyContent: "center", mt: 3 }}>
                <Button variant="outlined" disabled={loadingMore} onClick={() => void loadMore()}>
                  {loadingMore ? "Loading..." : "Load more orders"}
                </Button>
              </Box>
            )}
          </>
        )}
      </Container>
    </Box>
  );
}
