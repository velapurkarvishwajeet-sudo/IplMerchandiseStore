import { createTheme } from "@mui/material/styles";

const theme = createTheme({
  palette: {
    mode: "light",
    primary: {
      main: "#C62828",
      dark: "#A51F25",
      light: "#EF5350",
      contrastText: "#FFFFFF",
    },
    secondary: {
      main: "#111827",
      dark: "#080E19",
      light: "#263449",
      contrastText: "#FFFFFF",
    },
    background: {
      default: "#F6F7F9",
      paper: "#FFFFFF",
    },
    text: {
      primary: "#171C28",
      secondary: "#697386",
    },
    divider: "#E8EAF0",
  },
  typography: {
    fontFamily: [
      "Inter",
      "Roboto",
      "Arial",
      "sans-serif",
    ].join(","),
    h1: {
      fontWeight: 800,
      letterSpacing: "-0.045em",
    },
    h2: {
      fontWeight: 800,
      letterSpacing: "-0.035em",
    },
    h3: {
      fontWeight: 750,
      letterSpacing: "-0.025em",
    },
    button: {
      fontWeight: 700,
      textTransform: "none",
    },
  },
  shape: {
    borderRadius: 12,
  },
  components: {
    MuiButton: {
      styleOverrides: {
        root: {
          borderRadius: 10,
          padding: "10px 20px",
          boxShadow: "none",
        },
      },
    },
    MuiCard: {
      styleOverrides: {
        root: {
          borderRadius: 16,
          boxShadow: "0 5px 24px rgba(20, 30, 50, 0.055)",
        },
      },
    },
  },
});

export default theme;