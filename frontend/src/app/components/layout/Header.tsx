import { useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import {
  Avatar,
  Badge,
  Box,
  Button,
  Container,
  IconButton,
  ListItemIcon,
  ListItemText,
  Menu,
  MenuItem,
  Stack,
  Typography,
} from "@mui/material";
import MenuRoundedIcon from "@mui/icons-material/MenuRounded";
import CloseRoundedIcon from "@mui/icons-material/CloseRounded";
import LogoutRoundedIcon from "@mui/icons-material/LogoutRounded";
import ShoppingBagOutlinedIcon from "@mui/icons-material/ShoppingBagOutlined";
import HomeRoundedIcon from "@mui/icons-material/HomeRounded";
import StorefrontRoundedIcon from "@mui/icons-material/StorefrontRounded";
import GroupsRoundedIcon from "@mui/icons-material/GroupsRounded";
import ReceiptLongRoundedIcon from "@mui/icons-material/ReceiptLongRounded";
import PersonOutlineRoundedIcon from "@mui/icons-material/PersonOutlineRounded";
import LoginRoundedIcon from "@mui/icons-material/LoginRounded";

import { useCart } from "../../features/cart/CartContext";
import { useAuth } from "../../features/auth/AuthContext";
import { getCustomer } from "../../features/customer/customerApi";
import { useQuery } from "@tanstack/react-query";

const navigation = [
  { label: "Home", href: "/", icon: <HomeRoundedIcon fontSize="small" /> },
  { label: "Shop", href: "/shop", icon: <StorefrontRoundedIcon fontSize="small" /> },
  { label: "Franchises", href: "/#franchises", icon: <GroupsRoundedIcon fontSize="small" /> },
];

export default function Header() {
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [accountMenuAnchor, setAccountMenuAnchor] =
    useState<HTMLElement | null>(null);
  const navigate = useNavigate();
  const { pathname } = useLocation();

  const { itemCount } = useCart();
  const { user, isAuthenticated, isAdmin, logout } = useAuth();
  const isAdminConsole = isAdmin && pathname === "/admin";
  const { data: customer } = useQuery({
    queryKey: ["customer-profile", user?.customerId],
    queryFn: getCustomer,
    enabled: isAuthenticated && !isAdmin && Boolean(user?.customerId),
  });

  const closeMobileMenu = () => setMobileMenuOpen(false);
  const closeAccountMenu = () => setAccountMenuAnchor(null);

  const handleNavigation = (href: string) => {
    closeMobileMenu();
    closeAccountMenu();
    navigate(href);
  };

  const handleLogout = () => {
    closeMobileMenu();
    closeAccountMenu();
    logout();
    navigate("/");
  };

  return (
    <Box component="header">
      {!isAdmin && (
        <Box className="announcement-bar">
          <Container maxWidth="lg">
            <Typography variant="caption">
              MADE FOR THE FANS. BUILT FOR THE GAME.
            </Typography>
          </Container>
        </Box>
      )}

      <Box className="store-header">
        <Container maxWidth="lg">
          <Stack
            direction="row"
            spacing={0}
            sx={{
              alignItems: "center",
              justifyContent: "space-between",
            }}
            className="header-main"
          >
            <Box
              component="a"
              href={isAdmin ? "/admin" : "/"}
              className="brand"
              aria-label={
                isAdmin
                  ? "IPL Merchandise Store admin console"
                  : "IPL Merchandise Store home"
              }
              onClick={closeMobileMenu}
            >
              <Box className="brand-mark">IPL</Box>
              <Box>
                <Typography className="brand-name">
                  {isAdmin ? "ADMIN CONSOLE" : "MERCH STORE"}
                </Typography>
                <Typography className="brand-caption">
                  {isAdmin ? "MANAGE THE STORE. SERVE THE FANS." : "YOUR GAME. YOUR TEAM."}
                </Typography>
              </Box>
            </Box>

            <Stack
              direction="row"
              className="header-navigation-shell"
              sx={{ alignItems: "center", ml: "auto" }}
            >
              {!isAdmin && (
                <Stack
                  direction="row"
                  spacing={3}
                  className="desktop-navigation"
                  sx={{ alignItems: "center" }}
                >
                  {navigation.map((item) => (
                    <Button
                      key={item.label}
                      color="inherit"
                      className="nav-link"
                      startIcon={item.icon}
                      onClick={() => handleNavigation(item.href)}
                    >
                      {item.label}
                    </Button>
                  ))}
                </Stack>
              )}

              <Stack
                direction="row"
                sx={{ alignItems: "center" }}
                spacing={1}
              >
                {isAuthenticated ? (
                  <>
                    <IconButton
                      aria-label="Open account menu"
                      aria-haspopup="true"
                      aria-expanded={Boolean(accountMenuAnchor)}
                      onClick={(event) =>
                        setAccountMenuAnchor(event.currentTarget)
                      }
                    >
                      <Avatar
                        sx={{
                          width: 36,
                          height: 36,
                          backgroundColor: "#D92127",
                          fontSize: 15,
                          fontWeight: 800,
                        }}
                      >
                        {(customer?.fullName?.trim() || user?.email || "U")
                          .charAt(0)
                          .toUpperCase()}
                      </Avatar>
                    </IconButton>
                    <Menu
                      anchorEl={accountMenuAnchor}
                      open={Boolean(accountMenuAnchor)}
                      onClose={closeAccountMenu}
                      anchorOrigin={{ vertical: "bottom", horizontal: "right" }}
                      transformOrigin={{ vertical: "top", horizontal: "right" }}
                    >
                      {!isAdmin && (
                        <MenuItem onClick={() => handleNavigation("/orders")}>
                          <ListItemIcon>
                            <ReceiptLongRoundedIcon fontSize="small" />
                          </ListItemIcon>
                          <ListItemText>Orders</ListItemText>
                        </MenuItem>
                      )}
                      {!isAdmin && (
                        <MenuItem onClick={() => handleNavigation("/profile")}>
                          <ListItemIcon>
                            <PersonOutlineRoundedIcon fontSize="small" />
                          </ListItemIcon>
                          <ListItemText>Profile</ListItemText>
                        </MenuItem>
                      )}
                      {isAdmin && !isAdminConsole && (
                        <MenuItem onClick={() => handleNavigation("/admin")}>
                          Admin
                        </MenuItem>
                      )}
                      <MenuItem onClick={handleLogout}>
                        <ListItemIcon>
                          <LogoutRoundedIcon fontSize="small" />
                        </ListItemIcon>
                        <ListItemText>Logout</ListItemText>
                      </MenuItem>
                    </Menu>
                  </>
                ) : (
                  <Button
                    color="inherit"
                    onClick={() => handleNavigation("/login")}
                    className="nav-link nav-account-link"
                    startIcon={<LoginRoundedIcon fontSize="small" />}
                    sx={{ display: { xs: "none", md: "inline-flex" } }}
                  >
                    Sign in
                  </Button>
                )}

                {!isAdmin && (
                  <IconButton
                    aria-label={`Shopping bag with ${itemCount} items`}
                    onClick={() => handleNavigation("/cart")}
                    className="header-bag"
                  >
                    <Badge badgeContent={itemCount} color="primary" max={99}>
                      <ShoppingBagOutlinedIcon />
                    </Badge>
                  </IconButton>
                )}
              </Stack>
            </Stack>

            {!isAdmin && (
              <IconButton
                className="mobile-menu-button"
                aria-label={mobileMenuOpen ? "Close menu" : "Open menu"}
                onClick={() => setMobileMenuOpen((current) => !current)}
              >
                {mobileMenuOpen ? <CloseRoundedIcon /> : <MenuRoundedIcon />}
              </IconButton>
            )}
          </Stack>

          {mobileMenuOpen && !isAdmin && (
            <Stack className="mobile-navigation" spacing={1}>
              {navigation.map((item) => (
                <Button
                  key={item.label}
                  color="inherit"
                  onClick={() => handleNavigation(item.href)}
                  className="mobile-nav-link"
                  startIcon={item.icon}
                >
                  {item.label}
                </Button>
              ))}

              {!isAuthenticated && (
                <Button
                  color="inherit"
                  onClick={() => handleNavigation("/login")}
                  className="mobile-nav-link"
                  startIcon={<LoginRoundedIcon fontSize="small" />}
                >
                  Sign in
                </Button>
              )}

              <Button
                color="inherit"
                onClick={() => handleNavigation("/cart")}
                className="mobile-nav-link"
                startIcon={<ShoppingBagOutlinedIcon fontSize="small" />}
              >
                Shopping bag ({itemCount})
              </Button>
            </Stack>
          )}
        </Container>
      </Box>
    </Box>
  );
}