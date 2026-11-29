import { useEffect, useState } from "react";
import type { FormEvent } from "react";
import {
  Alert,
  Box,
  Button,
  Container,
  Divider,
  Stack,
  TextField,
  Typography,
} from "@mui/material";

import {
  addCustomerAddress,
  deleteCustomerAddress,
  getCustomer,
  setDefaultCustomerAddress,
  updateCustomerAddress,
  updateCustomerProfile,
} from "./customerApi";
import type {
  CustomerAddress,
  Customer,
  UpdateAddressRequest,
} from "./customerApi";
import { useAuth } from "../auth/AuthContext";

const emptyAddress: UpdateAddressRequest = {
  addressLine1: "",
  addressLine2: "",
  city: "",
  stateCode: "",
  postalCode: "",
  isDefault: false,
};

export default function ProfilePage() {
  const { isAuthenticated } = useAuth();
  const [customer, setCustomer] = useState<Customer | null>(null);
  const [fullName, setFullName] = useState("");
  const [phoneNumber, setPhoneNumber] = useState("");
  const [address, setAddress] =
    useState<UpdateAddressRequest>(emptyAddress);
  const [editingAddressId, setEditingAddressId] = useState("");
  const [showAddressForm, setShowAddressForm] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  const loadCustomer = async () => {
    const response = await getCustomer();
    setCustomer(response);
    setFullName(response.fullName);
    setPhoneNumber(response.phoneNumber ?? "");
  };

  useEffect(() => {
    if (isAuthenticated) {
      // eslint-disable-next-line react-hooks/set-state-in-effect
      void loadCustomer().catch((loadError) =>
        setError(loadError instanceof Error ? loadError.message : "Unable to load profile."),
      );
    }
  }, [isAuthenticated]);

  const saveProfile = async (event: FormEvent) => {
    event.preventDefault();
    setError("");
    setSuccess("");
    try {
      await updateCustomerProfile({
        fullName,
        phoneNumber: phoneNumber || null,
      });
      await loadCustomer();
      setSuccess("Profile updated.");
    } catch (saveError) {
      setError(saveError instanceof Error ? saveError.message : "Unable to update profile.");
    }
  };

  const openAddressForm = (existing?: CustomerAddress) => {
    setEditingAddressId(existing?.id ?? "");
    setAddress(
      existing
        ? {
            addressLine1: existing.addressLine1,
            addressLine2: existing.addressLine2 ?? "",
            city: existing.city,
            stateCode: existing.stateCode,
            postalCode: existing.postalCode,
            isDefault: existing.isDefault,
          }
        : emptyAddress,
    );
    setShowAddressForm(true);
  };

  const saveAddress = async (event: FormEvent) => {
    event.preventDefault();
    setError("");
    setSuccess("");

    if (!/^[A-Z]{2}$/.test(address.stateCode)) {
      setError("State code must contain exactly two letters.");
      return;
    }

    if (!/^[1-9][0-9]{5}$/.test(address.postalCode)) {
      setError("Postal code must be a valid six-digit Indian postal code.");
      return;
    }

    try {
      if (editingAddressId) {
        await updateCustomerAddress(editingAddressId, address);
      } else {
        await addCustomerAddress(address);
      }
      setShowAddressForm(false);
      await loadCustomer();
      setSuccess(editingAddressId ? "Address updated." : "Address added.");
    } catch (saveError) {
      setError(saveError instanceof Error ? saveError.message : "Unable to save address.");
    }
  };

  const removeAddress = async (addressId: string) => {
    setError("");
    try {
      await deleteCustomerAddress(addressId);
      await loadCustomer();
      setSuccess("Address removed.");
    } catch (removeError) {
      setError(removeError instanceof Error ? removeError.message : "Unable to remove address.");
    }
  };

  const makeDefault = async (addressId: string) => {
    setError("");
    try {
      await setDefaultCustomerAddress(addressId);
      await loadCustomer();
      setSuccess("Default address updated.");
    } catch (defaultError) {
      setError(defaultError instanceof Error ? defaultError.message : "Unable to update default address.");
    }
  };

  if (!isAuthenticated) {
    return (
      <Container maxWidth="sm" sx={{ py: 10 }}>
        <Alert severity="info">Sign in to manage your profile.</Alert>
      </Container>
    );
  }

  return (
    <Box sx={{ backgroundColor: "#F6F7F9", minHeight: "70vh" }}>
      <Container maxWidth="md" sx={{ py: { xs: 4, md: 6 } }}>
        <Typography component="h1" sx={{ fontSize: { xs: 30, md: 38 }, fontWeight: 900, mb: 3 }}>
          My profile
        </Typography>
        {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
        {success && <Alert severity="success" sx={{ mb: 2 }}>{success}</Alert>}

        <Box component="form" onSubmit={saveProfile} sx={{ p: 3, mb: 3, borderRadius: 3, backgroundColor: "#FFFFFF", border: "1px solid #EAECF0" }}>
          <Typography sx={{ fontSize: 18, fontWeight: 900, mb: 2 }}>Personal information</Typography>
          <Stack spacing={2}>
            <TextField label="Full name" value={fullName} onChange={(event) => setFullName(event.target.value)} required fullWidth />
            <TextField label="Phone number" value={phoneNumber} onChange={(event) => setPhoneNumber(event.target.value)} fullWidth />
            <Button type="submit" variant="contained" sx={{ alignSelf: "flex-start", backgroundColor: "#D92127" }}>Save profile</Button>
          </Stack>
        </Box>

        <Box sx={{ p: 3, borderRadius: 3, backgroundColor: "#FFFFFF", border: "1px solid #EAECF0" }}>
          <Stack direction="row" sx={{ justifyContent: "space-between", alignItems: "center", mb: 2 }}>
            <Typography sx={{ fontSize: 18, fontWeight: 900 }}>Addresses</Typography>
            <Button onClick={() => openAddressForm()} sx={{ color: "#D92127", fontWeight: 800 }}>Add address</Button>
          </Stack>

          {showAddressForm && (
            <Box component="form" onSubmit={saveAddress} sx={{ mb: 3 }}>
              <Stack spacing={2}>
                <TextField label="Address line 1" value={address.addressLine1} onChange={(event) => setAddress((current) => ({ ...current, addressLine1: event.target.value }))} required fullWidth />
                <TextField label="Address line 2" value={address.addressLine2 ?? ""} onChange={(event) => setAddress((current) => ({ ...current, addressLine2: event.target.value }))} fullWidth />
                <Stack direction={{ xs: "column", sm: "row" }} spacing={2}>
                  <TextField label="City" value={address.city} onChange={(event) => setAddress((current) => ({ ...current, city: event.target.value }))} required fullWidth />
                  <TextField label="State code" value={address.stateCode} onChange={(event) => setAddress((current) => ({ ...current, stateCode: event.target.value.toUpperCase() }))} required fullWidth slotProps={{ htmlInput: { maxLength: 2 } }} />
                  <TextField label="Postal code" value={address.postalCode} onChange={(event) => setAddress((current) => ({ ...current, postalCode: event.target.value }))} required fullWidth slotProps={{ htmlInput: { maxLength: 6 } }} />
                </Stack>
                <Stack direction="row" spacing={1}>
                  <Button type="submit" variant="contained" sx={{ backgroundColor: "#D92127" }}>Save address</Button>
                  <Button onClick={() => setShowAddressForm(false)} color="inherit">Cancel</Button>
                </Stack>
              </Stack>
              <Divider sx={{ mt: 3 }} />
            </Box>
          )}

          <Stack spacing={2}>
            {customer?.addresses.map((savedAddress) => (
              <Box key={savedAddress.id} sx={{ p: 2, borderRadius: 2, border: "1px solid #EAECF0" }}>
                <Typography sx={{ fontSize: 13, fontWeight: 900 }}>{savedAddress.addressLine1}{savedAddress.isDefault ? " · Default" : ""}</Typography>
                <Typography sx={{ fontSize: 12, color: "#788397" }}>
                  {[savedAddress.addressLine2, savedAddress.city, savedAddress.stateCode, savedAddress.postalCode].filter(Boolean).join(", ")}
                </Typography>
                <Stack direction="row" spacing={1} sx={{ mt: 1, flexWrap: "wrap" }}>
                  <Button size="small" onClick={() => openAddressForm(savedAddress)}>Edit</Button>
                  {!savedAddress.isDefault && <Button size="small" onClick={() => void makeDefault(savedAddress.id)}>Set default</Button>}
                  <Button size="small" color="error" onClick={() => void removeAddress(savedAddress.id)}>Delete</Button>
                </Stack>
              </Box>
            ))}
            {customer?.addresses.length === 0 && (
              <Typography sx={{ color: "#788397", fontSize: 13 }}>No saved addresses.</Typography>
            )}
          </Stack>
        </Box>
      </Container>
    </Box>
  );
}
