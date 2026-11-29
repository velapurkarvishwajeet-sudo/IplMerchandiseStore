import type * as React from "react";
import { useEffect } from "react";
import {
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Container,
  Stack,
  Typography,
} from "@mui/material";
import ArrowForwardRoundedIcon from "@mui/icons-material/ArrowForwardRounded";
import LocalShippingOutlinedIcon from "@mui/icons-material/LocalShippingOutlined";
import VerifiedOutlinedIcon from "@mui/icons-material/VerifiedOutlined";
import ReplayOutlinedIcon from "@mui/icons-material/ReplayOutlined";
import { Link, useLocation } from "react-router-dom";

import ProductArtwork from "../../components/common/ProductArtwork";
import ProductImage from "../../components/common/ProductImage";
import { useCatalogue } from "../shop/useCatalogue";
import type { ShopProduct } from "../shop/shopData";

export default function HomePage() {
  const { data, isLoading, isError, error, refetch } = useCatalogue();
  const { hash } = useLocation();

  useEffect(() => {
    if (hash === "#franchises") {
      document
        .getElementById("franchises")
        ?.scrollIntoView({ behavior: "smooth", block: "start" });
    }
  }, [hash]);

  const franchises = data?.franchises ?? [];
  const featuredProducts = data?.featuredProducts ?? [];
  const catalogueErrorMessage =
    error instanceof Error
      ? error.message
      : "The catalogue is temporarily unavailable. Please try again.";

  return (
    <>
      <Box component="section" id="home" className="hero-section">
        <Container maxWidth="lg">
          <Box className="hero-content">
            <Box className="hero-copy">
              <Chip label="THE FAN COLLECTION" className="hero-chip" size="small" />

              <Typography component="h1" className="hero-title">
                Wear the game.
                <br />
                <Box component="span">Own the moment.</Box>
              </Typography>

              <Typography className="hero-description">
                Celebrate your team with merchandise made for the fans who live
                every ball, every boundary and every win.
              </Typography>

              <Stack direction={{ xs: "column", sm: "row" }} spacing={2} className="hero-actions">
                <Button variant="contained" color="primary" size="large" href="#featured-products" endIcon={<ArrowForwardRoundedIcon />}>
                  Explore collection
                </Button>
                <Button variant="outlined" className="hero-secondary-button" size="large" href="#franchises">
                  Explore franchises
                </Button>
              </Stack>

              <Stack direction="row" spacing={3} className="hero-highlights">
                <Box>
                  <Typography className="hero-highlight-value">
                    {isLoading ? "—" : franchises.length}
                  </Typography>
                  <Typography className="hero-highlight-label">Franchises</Typography>
                </Box>
                <Box>
                  <Typography className="hero-highlight-value">100%</Typography>
                  <Typography className="hero-highlight-label">Fan spirit</Typography>
                </Box>
                <Box>
                  <Typography className="hero-highlight-value">INR</Typography>
                  <Typography className="hero-highlight-label">India store</Typography>
                </Box>
              </Stack>
            </Box>

            <Box className="hero-visual">
              <Box className="hero-orbit hero-orbit-one" />
              <Box className="hero-orbit hero-orbit-two" />
              <Box className="hero-product-card">
                <Box className="hero-product-heading">
                  <Typography>FEATURED DROP</Typography>
                  <Chip label="FAN EDITION" size="small" />
                </Box>
                <ProductArtwork color="#C62828" label="IPL" number="07" hero />
                <Box className="hero-product-footer">
                  <Box>
                    <Typography className="hero-product-name">The Fan Collection</Typography>
                    <Typography className="hero-product-subtitle">Made for match day</Typography>
                  </Box>
                  <Typography className="hero-product-price">SHOP NOW</Typography>
                </Box>
              </Box>
              <Box className="hero-floating-tag">
                <Typography variant="caption">YOUR TEAM. YOUR PRIDE.</Typography>
              </Box>
            </Box>
          </Box>
        </Container>
      </Box>

      <Box component="section" id="franchises" className="section-spacing">
        <Container maxWidth="lg">
          <Box className="section-heading">
            <Box>
              <Typography className="eyebrow">PICK YOUR SIDE</Typography>
              <Typography variant="h2" className="section-title">Shop by franchise</Typography>
              <Typography className="section-description">Your colours. Your players. Your team.</Typography>
            </Box>
            <Button component={Link} to="/shop" endIcon={<ArrowForwardRoundedIcon />} className="text-action">
              Explore merchandise
            </Button>
          </Box>

          {isLoading ? (
            <Typography>Loading franchises...</Typography>
          ) : isError ? (
            <Stack spacing={1}>
              <Typography color="error">{catalogueErrorMessage}</Typography>
              <Button onClick={() => refetch()}>Retry</Button>
            </Stack>
          ) : (
            <Box className="franchise-grid">
              {franchises.map((franchise) => (
                <Box
                  key={franchise.id}
                  component={Link}
                  to={`/shop?franchiseId=${encodeURIComponent(franchise.id)}`}
                  className="franchise-tile"
                  style={{
                    "--team-color": franchise.color,
                    "--team-accent": franchise.accentColor,
                  } as React.CSSProperties}
                  sx={{ textDecoration: "none" }}
                >
                  <Typography className="franchise-short-name">{franchise.shortName}</Typography>
                  <Typography className="franchise-name">{franchise.name}</Typography>
                  <Typography className="franchise-explore">
                    Explore collection
                    <ArrowForwardRoundedIcon fontSize="small" />
                  </Typography>
                </Box>
              ))}
            </Box>
          )}
        </Container>
      </Box>

      <Box component="section" id="featured-products" className="section-spacing featured-section">
        <Container maxWidth="lg">
          <Box className="section-heading">
            <Box>
              <Typography className="eyebrow">MADE FOR MATCH DAY</Typography>
              <Typography variant="h2" className="section-title">Featured merchandise</Typography>
              <Typography className="section-description">Fan favourites to show your colours.</Typography>
            </Box>
            <Button component={Link} to="/shop" endIcon={<ArrowForwardRoundedIcon />} className="text-action">
              View all collections
            </Button>
          </Box>

          {isLoading ? (
            <Typography>Loading featured products...</Typography>
          ) : isError ? (
            <Typography color="error">{catalogueErrorMessage}</Typography>
          ) : (
            <Box className="product-grid">
              {featuredProducts.map((product) => (
                <Card
                  key={product.id}
                  component={Link}
                  to={`/products/${product.id}`}
                  className="featured-product-card"
                  sx={{ textDecoration: "none", color: "inherit" }}
                >
                  <FeaturedProductVisual product={product} />
                  <CardContent className="product-card-content">
                    <Typography className="product-franchise">{product.franchise}</Typography>
                    <Typography className="product-name">{product.name}</Typography>
                    <Stack direction="row" sx={{ justifyContent: "space-between", alignItems: "center" }} className="product-price-row">
                      <Typography className="product-price">₹{product.price.toLocaleString("en-IN")}</Typography>
                      <Typography className="product-price-note">Inclusive of taxes</Typography>
                    </Stack>
                  </CardContent>
                </Card>
              ))}
            </Box>
          )}
        </Container>
      </Box>

      <Box component="section" id="why-shop" className="benefits-section section-spacing">
        <Container maxWidth="lg">
          <Box className="benefits-heading">
            <Typography className="eyebrow">THE STORE EXPERIENCE</Typography>
            <Typography variant="h2" className="section-title">Made for fans, from start to finish.</Typography>
          </Box>

          <Box className="benefits-grid">
            <Box className="benefit-item">
              <Box className="benefit-icon"><LocalShippingOutlinedIcon /></Box>
              <Typography className="benefit-title">Transparent shipping</Typography>
              <Typography className="benefit-description">Clear delivery charges based on your destination state.</Typography>
            </Box>
            <Box className="benefit-item">
              <Box className="benefit-icon"><VerifiedOutlinedIcon /></Box>
              <Typography className="benefit-title">Product confidence</Typography>
              <Typography className="benefit-description">Browse merchandise with clear product and size details.</Typography>
            </Box>
            <Box className="benefit-item">
              <Box className="benefit-icon"><ReplayOutlinedIcon /></Box>
              <Typography className="benefit-title">Order visibility</Typography>
              <Typography className="benefit-description">Keep track of your orders and their fulfilment status.</Typography>
            </Box>
          </Box>
        </Container>
      </Box>
    </>
  );
}

function FeaturedProductVisual({ product }: { product: ShopProduct }) {
  return (
    <Box className="product-card-visual">
      {product.tag && <Chip label={product.tag} size="small" className="product-tag" />}
      <ProductImage
        imageUrl={product.imageUrl}
        alt={product.name}
        category={product.category}
        franchiseCode={product.franchiseCode}
        color={product.color}
      />
    </Box>
  );
}