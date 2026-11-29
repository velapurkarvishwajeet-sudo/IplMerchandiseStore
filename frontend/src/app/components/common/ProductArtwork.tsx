import { Box, Typography } from "@mui/material";
import type { CSSProperties } from "react";

interface ProductArtworkProps {
  color: string;
  label?: string;
  number?: string;
  hero?: boolean;
}

export default function ProductArtwork({
  color,
  label = "FAN EDITION",
  number = "07",
  hero = false,
}: ProductArtworkProps) {
  return (
    <Box
      className={`product-artwork ${hero ? "product-artwork--hero" : ""}`}
      style={{ "--jersey-color": color } as CSSProperties}
    >
      <Box className="jersey-shape">
        <Typography className="jersey-label">
          {label}
        </Typography>

        <Typography className="jersey-number">
          {number}
        </Typography>

        <Typography className="jersey-caption">
          IPL COLLECTION
        </Typography>
      </Box>
    </Box>
  );
}