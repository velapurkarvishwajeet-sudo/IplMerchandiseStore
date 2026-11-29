import { useState } from "react";
import type { FormEvent } from "react";
import {
  Alert,
  Box,
  Button,
  Container,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { Link, useNavigate, useSearchParams } from "react-router-dom";

import { useAuth } from "./AuthContext";

interface AuthPageProps {
  mode: "login" | "register";
}

export default function AuthPage({ mode }: AuthPageProps) {
  const isRegister = mode === "register";
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const { login, register } = useAuth();

  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [phoneNumber, setPhoneNumber] = useState("");
  const [error, setError] = useState("");
  const [submitting, setSubmitting] = useState(false);

  const returnTo = searchParams.get("returnTo") || "/";

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setError("");
    setSubmitting(true);

    try {
      if (isRegister) {
        await register({
          fullName,
          email,
          password,
          phoneNumber,
        });
      } else {
        await login({
          email,
          password,
        });
      }

      navigate(returnTo, { replace: true });
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : isRegister
            ? "Unable to create your account. Check your details and try again."
            : "Unable to sign in. Check your details and try again.",
      );
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Box sx={{ backgroundColor: "#F6F7F9", minHeight: "70vh", py: 7 }}>
      <Container maxWidth="sm">
        <Box
          sx={{
            backgroundColor: "#FFFFFF",
            border: "1px solid #EAECF0",
            borderRadius: 3,
            p: { xs: 3, sm: 5 },
          }}
        >
          <Typography
            component="h1"
            sx={{
              fontSize: 30,
              fontWeight: 900,
              color: "#111827",
              mb: 1,
            }}
          >
            {isRegister ? "Create your account" : "Welcome back"}
          </Typography>

          <Typography sx={{ color: "#788397", fontSize: 14, mb: 3 }}>
            {isRegister
              ? "Join the IPL Merchandise Store and support your team."
              : "Sign in to access your account and shopping bag."}
          </Typography>

          {error && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {error}
            </Alert>
          )}

          <Box component="form" onSubmit={handleSubmit}>
            <Stack spacing={2}>
              {isRegister && (
                <TextField
                  label="Full name"
                  value={fullName}
                  onChange={(event) => setFullName(event.target.value)}
                  required
                  fullWidth
                  autoComplete="name"
                />
              )}

              <TextField
                label="Email address"
                type="email"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                required
                fullWidth
                autoComplete="email"
              />

              {isRegister && (
                <TextField
                  label="Phone number"
                  value={phoneNumber}
                  onChange={(event) => setPhoneNumber(event.target.value)}
                  required
                  fullWidth
                  autoComplete="tel"
                  placeholder="+919876543211"
                />
              )}

              <TextField
                label="Password"
                type="password"
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                required
                fullWidth
                error={Boolean(error && isRegister && !/[^a-zA-Z0-9]/.test(password))}
                helperText={
                  isRegister
                    ? "Use at least 8 characters and include a symbol, such as ! or #."
                    : undefined
                }
                autoComplete={
                  isRegister ? "new-password" : "current-password"
                }
              />

              <Button
                type="submit"
                variant="contained"
                disabled={submitting}
                sx={{
                  py: 1.4,
                  backgroundColor: "#D92127",
                  fontWeight: 900,
                  textTransform: "none",
                  "&:hover": { backgroundColor: "#B91C1C" },
                }}
              >
                {submitting
                  ? "Please wait..."
                  : isRegister
                    ? "Create account"
                    : "Sign in"}
              </Button>
            </Stack>
          </Box>

          <Typography
            sx={{
              mt: 3,
              textAlign: "center",
              fontSize: 13,
              color: "#788397",
            }}
          >
            {isRegister
              ? "Already have an account? "
              : "Don't have an account? "}

            <Box
              component={Link}
              to={`${isRegister ? "/login" : "/register"}?returnTo=${encodeURIComponent(returnTo)}`}
              sx={{
                color: "#D92127",
                fontWeight: 800,
                textDecoration: "none",
              }}
            >
              {isRegister ? "Sign in" : "Create account"}
            </Box>
          </Typography>
        </Box>
      </Container>
    </Box>
  );
}