import { Box, Container, Stack, Typography } from "@mui/material";

export default function Footer() {
  return (
    <Box component="footer" className="store-footer">
      <Container maxWidth="lg">
        <Stack
          direction={{ xs: "column", sm: "row" }}
          spacing={2}
          sx={{
            alignItems: { xs: "flex-start", sm: "center" },
            justifyContent: "space-between",
        }}
        >
          <Box>
            <Typography className="footer-brand">
              IPL MERCH STORE
            </Typography>
            <Typography variant="body2" className="footer-description">
              Bringing fans closer to the game.
            </Typography>
          </Box>

          <Typography variant="caption" className="footer-copyright">
            © {new Date().getFullYear()} IPL Merchandise Store. All rights reserved.
          </Typography>
        </Stack>
      </Container>
    </Box>
  );
}