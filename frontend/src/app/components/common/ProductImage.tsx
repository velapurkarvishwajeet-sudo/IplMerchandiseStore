import { useState } from "react";
import { Box, Typography } from "@mui/material";
import CheckroomRoundedIcon from "@mui/icons-material/CheckroomRounded";
import DryCleaningRoundedIcon from "@mui/icons-material/DryCleaningRounded";
import EmojiEventsRoundedIcon from "@mui/icons-material/EmojiEventsRounded";
import SportsBaseballRoundedIcon from "@mui/icons-material/SportsBaseballRounded";

interface ProductImageProps {
  imageUrl?: string | null;
  alt: string;
  category: string;
  franchiseCode: string;
  color: string;
}

function CategoryIcon({ category }: { category: string }) {
  const iconProps = {
    "data-testid": `product-fallback-icon-${category.toLowerCase()}`,
    sx: { fontSize: 56 },
  };

  switch (category) {
    case "Jerseys":
      return <CheckroomRoundedIcon {...iconProps} />;
    case "Caps":
      return <SportsBaseballRoundedIcon {...iconProps} />;
    case "Scarves":
      return <DryCleaningRoundedIcon {...iconProps} />;
    default:
      return <EmojiEventsRoundedIcon {...iconProps} />;
  }
}

export default function ProductImage({
  imageUrl,
  alt,
  category,
  franchiseCode,
  color,
}: ProductImageProps) {
  const [failedImageUrl, setFailedImageUrl] = useState<string | null>(null);

  if (imageUrl && failedImageUrl !== imageUrl) {
    return (
      <Box
        component="img"
        src={imageUrl}
        alt={alt}
        onError={() => setFailedImageUrl(imageUrl)}
        sx={{ width: "100%", height: "100%", objectFit: "contain", p: 2 }}
      />
    );
  }

  return (
    <Box
      role="img"
      aria-label={`${alt} image unavailable`}
      sx={{
        width: "100%",
        height: "100%",
        display: "flex",
        flexDirection: "column",
        alignItems: "center",
        justifyContent: "center",
        gap: 1,
        color,
      }}
    >
      <Box
        sx={{
          width: "min(52%, 120px)",
          aspectRatio: "1",
          display: "grid",
          placeItems: "center",
          borderRadius: "50%",
          backgroundColor: `${color}18`,
          border: `1px solid ${color}55`,
        }}
      >
        <CategoryIcon category={category} />
      </Box>
      <Typography sx={{ fontSize: 11, fontWeight: 900, letterSpacing: 1.2 }}>
        {franchiseCode}
      </Typography>
    </Box>
  );
}
