import { useEffect, useState } from "react";
import type { FormEvent } from "react";
import { useNavigate } from "react-router-dom";
import {
  Alert,
  Box,
  Button,
  Container,
  Divider,
  FormControl,
  FormControlLabel,
  Radio,
  RadioGroup,
  Checkbox,
  Stack,
  TextField,
  Typography,
} from "@mui/material";

import { useCart } from "../cart/CartContext";
import { useAuth } from "../auth/AuthContext";
import {
  addCustomerAddress,
  getCustomer,
} from "../customer/customerApi";
import type { CustomerAddress } from "../customer/customerApi";
import { checkout, getShippingRates } from "./orderApi";
import type { ShippingRate } from "./orderApi";

function formatPrice(price: number) {
  return `₹${price.toLocaleString("en-IN")}`;
}

export default function CheckoutPage() {
  const navigate = useNavigate();
  const { isAuthenticated } = useAuth();
  const {
    items,
    subtotal,
    currentSubtotal,
    hasPriceChanges,
    isLoading: cartLoading,
    refreshCart,
  } = useCart();

  const [addresses, setAddresses] = useState<CustomerAddress[]>([]);
  const [shippingRates, setShippingRates] = useState<ShippingRate[]>([]);
  const [addressId, setAddressId] = useState("");
  const [showAddressForm, setShowAddressForm] = useState(false);
  const [error, setError] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [addressLine1, setAddressLine1] = useState("");
  const [addressLine2, setAddressLine2] = useState("");
  const [city, setCity] = useState("");
  const [stateCode, setStateCode] = useState("");
  const [postalCode, setPostalCode] = useState("");
  const [priceAcknowledged, setPriceAcknowledged] = useState(false);
  const [shippingRatesLoading, setShippingRatesLoading] = useState(true);
  const [shippingRatesError, setShippingRatesError] = useState("");

  const loadAddresses = async () => {
    const customer = await getCustomer();
    setAddresses(customer.addresses);
    const defaultAddress =
      customer.addresses.find((address) => address.isDefault) ??
      customer.addresses[0];
    if (defaultAddress) setAddressId(defaultAddress.id);
  };

  useEffect(() => {
    if (!isAuthenticated) return;
    // eslint-disable-next-line react-hooks/set-state-in-effect
    void loadAddresses().catch((loadError) => {
      setError(
        loadError instanceof Error
          ? loadError.message
          : "Unable to load addresses.",
      );
    });
  }, [isAuthenticated]);

  useEffect(() => {
    let isCurrent = true;
    getShippingRates()
      .then((rates) => {
        if (isCurrent) setShippingRates(rates);
      })
      .catch((loadError) => {
        if (isCurrent) {
          setShippingRatesError(
            loadError instanceof Error
              ? loadError.message
              : "Unable to load shipping charges.",
          );
        }
      })
      .finally(() => {
        if (isCurrent) setShippingRatesLoading(false);
      });

    return () => {
      isCurrent = false;
    };
  }, []);

  if (!isAuthenticated) {
    return (
      <Container maxWidth="sm" sx={{ py: 10, textAlign: "center" }}>
        <Typography sx={{ fontSize: 24, fontWeight: 900, mb: 2 }}>
          Sign in to checkout
        </Typography>
        <Button
          variant="contained"
          onClick={() => navigate("/login?returnTo=%2Fcheckout")}
          sx={{ backgroundColor: "#D92127" }}
        >
          Sign in
        </Button>
      </Container>
    );
  }

  const submitAddress = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setSubmitting(true);
    setError("");

    try {
      await addCustomerAddress({
        addressLine1,
        addressLine2: addressLine2 || null,
        city,
        stateCode,
        postalCode,
        isDefault: addresses.length === 0,
      });
      setAddressLine1("");
      setAddressLine2("");
      setCity("");
      setStateCode("");
      setPostalCode("");
      setShowAddressForm(false);
      await loadAddresses();
    } catch (addressError) {
      setError(
        addressError instanceof Error
          ? addressError.message
          : "Unable to add the address.",
      );
    } finally {
      setSubmitting(false);
    }
  };

  const submitCheckout = async () => {
    if (!addressId) {
      setError("Please select or add a delivery address.");
      return;
    }

    if (shippingCharge === undefined) {
      setError("Shipping is unavailable for the selected address.");
      return;
    }

    if (hasPriceChanges && !priceAcknowledged) {
      setError("Please acknowledge the updated product prices.");
      return;
    }

    setSubmitting(true);
    setError("");

    try {
      const order = await checkout({
        addressId,
        acceptedSubtotal: hasPriceChanges ? currentSubtotal : null,
      });
      await refreshCart();
      navigate(`/orders/${order.id}`, { replace: true });
    } catch (checkoutError) {
      setError(
        checkoutError instanceof Error
          ? checkoutError.message
          : "Unable to complete checkout.",
      );
    } finally {
      setSubmitting(false);
    }
  };

  const selectedAddress = addresses.find((address) => address.id === addressId);
  const selectedRate = selectedAddress
    ? shippingRates.find(
        (rate) =>
          rate.stateCode.toUpperCase() ===
          selectedAddress.stateCode.toUpperCase(),
      )
    : undefined;
  const shippingCharge = selectedRate?.shippingCharge;
  const checkoutSubtotal = hasPriceChanges ? currentSubtotal : subtotal;

  return (
    <Box sx={{ backgroundColor: "#F6F7F9", minHeight: "70vh" }}>
      <Container maxWidth="lg" sx={{ py: { xs: 4, md: 6 } }}>
        <Typography component="h1" sx={{ fontSize: { xs: 30, md: 38 }, fontWeight: 900, mb: 4 }}>
          Checkout
        </Typography>

        {error && <Alert severity="error" sx={{ mb: 3 }}>{error}</Alert>}

        {cartLoading ? (
          <Typography>Loading cart...</Typography>
        ) : items.length === 0 ? (
          <Alert severity="info">
            Your cart is empty.
          </Alert>
        ) : (
          <Box sx={{ display: "grid", gridTemplateColumns: { xs: "1fr", md: "1fr 330px" }, gap: 3, alignItems: "start" }}>
            <Stack spacing={3}>
              <Box sx={{ p: 3, borderRadius: 3, backgroundColor: "#FFFFFF", border: "1px solid #EAECF0" }}>
                <Typography sx={{ fontSize: 18, fontWeight: 900, mb: 2 }}>
                  Delivery address
                </Typography>

                {addresses.length > 0 ? (
                  <FormControl fullWidth>
                    <RadioGroup value={addressId} onChange={(event) => setAddressId(event.target.value)}>
                      {addresses.map((address) => (
                        <FormControlLabel
                          key={address.id}
                          value={address.id}
                          control={<Radio />}
                          label={
                            <Box>
                              <Typography sx={{ fontSize: 13, fontWeight: 800 }}>{address.addressLine1}</Typography>
                              <Typography sx={{ fontSize: 12, color: "#788397" }}>
                                {[address.addressLine2, address.city, address.stateCode, address.postalCode].filter(Boolean).join(", ")}
                              </Typography>
                            </Box>
                          }
                        />
                      ))}
                    </RadioGroup>
                  </FormControl>
                ) : (
                  <Typography sx={{ color: "#788397", fontSize: 13 }}>No saved addresses.</Typography>
                )}

                <Button onClick={() => setShowAddressForm((current) => !current)} sx={{ mt: 1, color: "#D92127", textTransform: "none", fontWeight: 800 }}>
                  {showAddressForm ? "Cancel" : "Add delivery address"}
                </Button>

                {showAddressForm && (
                  <Box component="form" onSubmit={submitAddress} sx={{ mt: 2 }}>
                    <Stack spacing={2}>
                      <TextField label="Address line 1" value={addressLine1} onChange={(event) => setAddressLine1(event.target.value)} required fullWidth />
                      <TextField label="Address line 2" value={addressLine2} onChange={(event) => setAddressLine2(event.target.value)} fullWidth />
                      <Stack direction={{ xs: "column", sm: "row" }} spacing={2}>
                        <TextField label="City" value={city} onChange={(event) => setCity(event.target.value)} required fullWidth />
                        <TextField label="State code" value={stateCode} onChange={(event) => setStateCode(event.target.value.toUpperCase())} required fullWidth slotProps={{ htmlInput: { maxLength: 2 } }} />
                        <TextField label="Postal code" value={postalCode} onChange={(event) => setPostalCode(event.target.value)} required fullWidth slotProps={{ htmlInput: { maxLength: 6 } }} />
                      </Stack>
                      <Button type="submit" variant="outlined" disabled={submitting} sx={{ alignSelf: "flex-start", color: "#D92127", borderColor: "#D92127" }}>
                        Save address
                      </Button>
                    </Stack>
                  </Box>
                )}
              </Box>

              <Box sx={{ p: 3, borderRadius: 3, backgroundColor: "#FFFFFF", border: "1px solid #EAECF0" }}>
                <Typography sx={{ fontSize: 18, fontWeight: 900, mb: 2 }}>Payment</Typography>
                <Typography sx={{ fontSize: 13, color: "#788397" }}>Cash on Delivery</Typography>
              </Box>
            </Stack>

            <Box sx={{ p: 3, borderRadius: 3, backgroundColor: "#FFFFFF", border: "1px solid #EAECF0" }}>
              <Typography sx={{ fontSize: 18, fontWeight: 900, mb: 2 }}>Order summary</Typography>
              {items.map((item) => (
                <Stack key={item.variantId} direction="row" sx={{ justifyContent: "space-between", mb: 1 }}>
                  <Typography sx={{ fontSize: 12, color: "#788397" }}>{item.product?.name ?? "Merchandise"} × {item.quantity}</Typography>
                  <Typography sx={{ fontSize: 12, fontWeight: 800 }}>{formatPrice(item.totalPrice)}</Typography>
                </Stack>
              ))}
              <Divider sx={{ my: 2 }} />
              {hasPriceChanges && (
                <Alert severity="warning" sx={{ mb: 2 }}>
                  <Typography sx={{ fontSize: 12, mb: 1 }}>
                    Product prices changed. Updated subtotal: {formatPrice(currentSubtotal)}
                  </Typography>
                  <Stack direction="row" sx={{ alignItems: "center" }}>
                    <Checkbox
                      checked={priceAcknowledged}
                      onChange={(event) => setPriceAcknowledged(event.target.checked)}
                      size="small"
                    />
                    <Typography sx={{ fontSize: 12, fontWeight: 700 }}>
                      I accept the updated subtotal
                    </Typography>
                  </Stack>
                </Alert>
              )}
              <Stack direction="row" sx={{ justifyContent: "space-between", mb: 2 }}>
                <Typography sx={{ fontWeight: 900 }}>Subtotal</Typography>
                <Typography sx={{ fontWeight: 900, fontSize: 18 }}>{formatPrice(checkoutSubtotal)}</Typography>
              </Stack>
              <Stack direction="row" sx={{ justifyContent: "space-between", mb: 2 }}>
                <Typography sx={{ color: "#788397", fontSize: 13 }}>Shipping</Typography>
                <Typography sx={{ color: shippingRatesError ? "#B91C1C" : "#788397", fontSize: 13 }}>
                  {shippingRatesLoading
                    ? "Calculating..."
                    : shippingRatesError
                      ? "Unavailable"
                      : shippingCharge === undefined
                        ? selectedAddress
                          ? "Unavailable for this address"
                          : "Select an address"
                        : formatPrice(shippingCharge)}
                </Typography>
              </Stack>
              {shippingRatesError && (
                <Alert severity="error" sx={{ mb: 2 }}>
                  {shippingRatesError}
                </Alert>
              )}
              <Divider sx={{ my: 2 }} />
              <Stack direction="row" sx={{ justifyContent: "space-between", mb: 2 }}>
                <Typography sx={{ fontWeight: 900 }}>Grand total</Typography>
                <Typography sx={{ fontWeight: 900, fontSize: 18 }}>
                  {shippingCharge === undefined
                    ? "—"
                    : formatPrice(checkoutSubtotal + shippingCharge)}
                </Typography>
              </Stack>
              <Button fullWidth variant="contained" disabled={submitting || shippingRatesLoading || Boolean(addressId && shippingCharge === undefined)} onClick={submitCheckout} sx={{ py: 1.4, backgroundColor: "#D92127", fontWeight: 900, "&:hover": { backgroundColor: "#B91C1C" } }}>
                {submitting ? "Placing order..." : "Place order"}
              </Button>
            </Box>
          </Box>
        )}
      </Container>
    </Box>
  );
}
