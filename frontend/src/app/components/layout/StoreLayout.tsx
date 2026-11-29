import { Box } from "@mui/material";
import { Outlet } from "react-router-dom";
import Header from "./Header";
import Footer from "./Footer";
import { useAuth } from "../../features/auth/AuthContext";

export default function StoreLayout() {
  const { isAdmin } = useAuth();

  return (
    <Box className="store-app">
      <Header />

      <Box component="main">
        <Outlet />
      </Box>

      {!isAdmin && <Footer />}
    </Box>
  );
}