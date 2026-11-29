import { Navigate, Route, Routes } from "react-router-dom";
import { Box, Button, Container, Typography } from "@mui/material";

import StoreLayout from "./components/layout/StoreLayout";
import HomePage from "./features/home/HomePage";
import ShopPage from "./features/shop/ShopPage";
import ProductDetailsPage from "./features/products/ProductDetailsPage";
import CartPage from "./features/cart/CartPage";
import AuthPage from "./features/auth/AuthPage";
import CheckoutPage from "./features/orders/CheckoutPage";
import OrdersPage from "./features/orders/OrdersPage";
import OrderDetailsPage from "./features/orders/OrderDetailsPage";
import ProfilePage from "./features/customer/ProfilePage";
import AdminPage from "./features/admin/AdminPage";
import RoleRoute from "./components/routing/RoleRoute";
import { useAuth } from "./features/auth/AuthContext";

function HomeLandingRoute() {
  const { isAdmin } = useAuth();
  return isAdmin ? <Navigate to="/admin" replace /> : <HomePage />;
}

function NotFoundPage() {
  return (
    <Container maxWidth="lg">
      <Box className="not-found-page">
        <Typography variant="h2">404</Typography>
        <Typography variant="h5">Page not found</Typography>
        <Button href="/" variant="contained">
          Back to home
        </Button>
      </Box>
    </Container>
  );
}

export default function AppRoutes() {
  return (
    <Routes>
      <Route element={<StoreLayout />}>
        <Route index element={<HomeLandingRoute />} />
        <Route path="shop" element={<ShopPage />} />
        <Route path="products/:productId" element={<ProductDetailsPage />} />
        <Route path="cart" element={<CartPage />} />
        <Route path="checkout" element={<CheckoutPage />} />
        <Route path="orders" element={<OrdersPage />} />
        <Route path="orders/:orderId" element={<OrderDetailsPage />} />
        <Route path="profile" element={<ProfilePage />} />
        <Route
          path="admin"
          element={
            <RoleRoute role="Admin" redirectTo="/">
              <AdminPage />
            </RoleRoute>
          }
        />
        <Route path="login" element={<AuthPage mode="login" />} />
        <Route path="register" element={<AuthPage mode="register" />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}