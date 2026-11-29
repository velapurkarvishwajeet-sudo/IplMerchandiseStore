import { useEffect, useMemo, useState } from "react";
import type { FormEvent } from "react";
import {
  Box,
  Button,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  IconButton,
  MenuItem,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TextField,
  Tooltip,
  Typography,
} from "@mui/material";
import AddRoundedIcon from "@mui/icons-material/AddRounded";
import DeleteOutlineRoundedIcon from "@mui/icons-material/DeleteOutlineRounded";
import EditRoundedIcon from "@mui/icons-material/EditRounded";
import RestoreRoundedIcon from "@mui/icons-material/RestoreRounded";
import SearchRoundedIcon from "@mui/icons-material/SearchRounded";

import {
  createShippingRate,
  deactivateShippingRate,
  getShippingRates,
  updateShippingRate,
} from "./adminApi";
import type { ShippingRate } from "./adminApi";
import type { AdminTabProps } from "./adminTabTypes";

export default function ShippingRatesAdminTab({
  runAction,
  setError,
}: AdminTabProps) {
  const [shippingRates, setShippingRates] = useState<ShippingRate[]>([]);
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState<"all" | "active" | "inactive">("all");
  const [editingRate, setEditingRate] = useState<ShippingRate | null>(null);
  const [isDialogOpen, setIsDialogOpen] = useState(false);
  const [rateToDeactivate, setRateToDeactivate] = useState<ShippingRate | null>(null);
  const [deleteConfirmationText, setDeleteConfirmationText] = useState("");
  const [stateCode, setStateCode] = useState("");
  const [stateName, setStateName] = useState("");
  const [shippingCharge, setShippingCharge] = useState("99");

  const loadShippingRates = async () => setShippingRates(await getShippingRates());

  useEffect(() => {
    let isCurrent = true;
    void getShippingRates()
      .then((rates) => {
        if (isCurrent) setShippingRates(rates);
      })
      .catch((loadError: unknown) => {
        if (isCurrent)
          setError(loadError instanceof Error ? loadError.message : "Unable to load shipping rates.");
      });

    return () => {
      isCurrent = false;
    };
  }, [setError]);

  const visibleRates = useMemo(() => {
    const normalizedSearch = search.trim().toLowerCase();
    return shippingRates.filter((rate) => {
      const matchesSearch =
        !normalizedSearch ||
        rate.stateCode.toLowerCase().includes(normalizedSearch) ||
        (rate.stateName ?? "").toLowerCase().includes(normalizedSearch);
      const matchesStatus =
        statusFilter === "all" ||
        (statusFilter === "active" && rate.isActive) ||
        (statusFilter === "inactive" && !rate.isActive);
      return matchesSearch && matchesStatus;
    });
  }, [search, shippingRates, statusFilter]);

  const openCreator = () => {
    setEditingRate(null);
    setStateCode("");
    setStateName("");
    setShippingCharge("99");
    setIsDialogOpen(true);
  };

  const openEditor = (rate: ShippingRate) => {
    setEditingRate(rate);
    setStateCode(rate.stateCode);
    setStateName(rate.stateName ?? "");
    setShippingCharge(String(rate.shippingCharge));
    setIsDialogOpen(true);
  };

  const submitRate = (event: FormEvent) => {
    event.preventDefault();
    const normalizedCode = stateCode.trim().toUpperCase();
    if (!/^[A-Z]{2}$/.test(normalizedCode)) {
      setError("State code must contain exactly two letters.");
      return;
    }

    void runAction(
      async () => {
        if (editingRate) {
          await updateShippingRate(normalizedCode, {
            stateName: stateName.trim() || null,
            shippingCharge: Number(shippingCharge),
          });
        } else {
          await createShippingRate({
            stateCode: normalizedCode,
            stateName: stateName.trim() || null,
            shippingCharge: Number(shippingCharge),
          });
        }
        setIsDialogOpen(false);
        setEditingRate(null);
      },
      editingRate ? "Shipping rate updated." : "Shipping rate created.",
      loadShippingRates,
    );
  };

  const deactivateRate = () => {
    if (!rateToDeactivate || deleteConfirmationText.trim().toUpperCase() !== "DELETE")
      return;
    const rate = rateToDeactivate;
    void runAction(
      () => deactivateShippingRate(rate.stateCode),
      "Shipping rate deactivated.",
      loadShippingRates,
    );
    setRateToDeactivate(null);
    setDeleteConfirmationText("");
  };

  const reactivateRate = (rate: ShippingRate) => {
    void runAction(
      () => createShippingRate({
        stateCode: rate.stateCode,
        stateName: rate.stateName,
        shippingCharge: rate.shippingCharge,
      }),
      "Shipping rate reactivated.",
      loadShippingRates,
    );
  };

  return (
    <>
      <Box
        sx={{
          p: { xs: 2, md: 3 },
          borderRadius: 3,
          backgroundColor: "#FFFFFF",
          border: "1px solid #EAECF0",
          boxShadow: "0 10px 30px rgba(15, 23, 42, 0.04)",
        }}
      >
        <Stack
          direction={{ xs: "column", md: "row" }}
          spacing={2}
          sx={{ alignItems: { xs: "stretch", md: "center" }, justifyContent: "space-between", mb: 2 }}
        >
          <Typography sx={{ fontSize: 20, fontWeight: 900, color: "#172033" }}>
            Shipping rates
          </Typography>
          <Stack
            direction={{ xs: "column", sm: "row" }}
            spacing={1.25}
            sx={{ alignItems: { xs: "stretch", sm: "center" } }}
          >
            <TextField
              label="Search shipping rates"
              placeholder="State or code"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              size="small"
              sx={{ minWidth: { sm: 220 } }}
              slotProps={{ input: { startAdornment: <SearchRoundedIcon fontSize="small" sx={{ mr: 1, color: "#788397" }} /> } }}
            />
            <TextField
              select
              label="Status"
              value={statusFilter}
              onChange={(event) => setStatusFilter(event.target.value as typeof statusFilter)}
              size="small"
              sx={{ minWidth: 130 }}
            >
              <MenuItem value="all">All statuses</MenuItem>
              <MenuItem value="active">Active</MenuItem>
              <MenuItem value="inactive">Inactive</MenuItem>
            </TextField>
            <Typography sx={{ fontSize: 13, color: "#788397" }}>
              {visibleRates.length} of {shippingRates.length}
            </Typography>
            <Tooltip title="Add shipping rate">
              <IconButton
                aria-label="Add shipping rate"
                onClick={openCreator}
                sx={{
                  width: 42,
                  height: 42,
                  color: "#FFFFFF",
                  backgroundColor: "#D92127",
                  "&:hover": { backgroundColor: "#B91C22" },
                }}
              >
                <AddRoundedIcon />
              </IconButton>
            </Tooltip>
          </Stack>
        </Stack>
        <Divider sx={{ mb: 1.5 }} />
        {shippingRates.length === 0 ? (
          <Typography sx={{ color: "#788397", py: 2 }}>No shipping rates found.</Typography>
        ) : visibleRates.length === 0 ? (
          <Typography sx={{ color: "#788397", py: 3, textAlign: "center" }}>
            No shipping rates match your search and status filters.
          </Typography>
        ) : (
          <TableContainer sx={{ overflowX: "auto", border: "1px solid #E8ECF3", borderRadius: 2 }}>
            <Table
              size="small"
              aria-label="All shipping rates"
              sx={{
                minWidth: 720,
                "& .MuiTableCell-root": { px: 2, py: 1.7, borderBottomColor: "#EDF0F5" },
              }}
            >
              <TableHead sx={{ backgroundColor: "#F4F6FA" }}>
                <TableRow>
                  {["State code", "State", "Shipping charge", "Status"].map((heading) => (
                    <TableCell
                      key={heading}
                      sx={{ color: "#596579", fontSize: 11, fontWeight: 900, letterSpacing: 0.7, textTransform: "uppercase" }}
                    >
                      {heading}
                    </TableCell>
                  ))}
                  <TableCell align="right" />
                </TableRow>
              </TableHead>
              <TableBody>
                {visibleRates.map((rate) => (
                  <TableRow
                    key={rate.stateCode}
                    hover
                    sx={{
                      "&:nth-of-type(even)": { backgroundColor: "#FAFBFD" },
                      "&:hover": { backgroundColor: "#EFF5FF !important" },
                      "&:last-child td": { borderBottom: 0 },
                    }}
                  >
                    <TableCell sx={{ fontWeight: 800 }}>{rate.stateCode}</TableCell>
                    <TableCell>{rate.stateName || "—"}</TableCell>
                    <TableCell>₹{rate.shippingCharge.toFixed(2)}</TableCell>
                    <TableCell>
                      <Chip
                        label={rate.isActive ? "Active" : "Inactive"}
                        size="small"
                        sx={{
                          backgroundColor: rate.isActive ? "#E8F7EF" : "#F0F1F4",
                          color: rate.isActive ? "#16794A" : "#596579",
                          fontWeight: 800,
                        }}
                      />
                    </TableCell>
                    <TableCell align="right">
                      <Stack direction="row" spacing={0.5} sx={{ justifyContent: "flex-end" }}>
                        <Tooltip title={`Edit ${rate.stateCode}`}>
                          <IconButton
                            aria-label={`Edit ${rate.stateCode}`}
                            size="small"
                            onClick={() => openEditor(rate)}
                            sx={{ color: "#2857A4", "&:hover": { backgroundColor: "#E8F0FF" } }}
                          >
                            <EditRoundedIcon fontSize="small" />
                          </IconButton>
                        </Tooltip>
                        {rate.isActive ? (
                          <Tooltip title={`Delete ${rate.stateCode}`}>
                            <IconButton
                              aria-label={`Delete ${rate.stateCode}`}
                              size="small"
                              color="error"
                              onClick={() => {
                                setRateToDeactivate(rate);
                                setDeleteConfirmationText("");
                              }}
                              sx={{ "&:hover": { backgroundColor: "#FDEBEC" } }}
                            >
                              <DeleteOutlineRoundedIcon fontSize="small" />
                            </IconButton>
                          </Tooltip>
                        ) : (
                          <Tooltip title={`Reactivate ${rate.stateCode}`}>
                            <IconButton
                              aria-label={`Reactivate ${rate.stateCode}`}
                              size="small"
                              onClick={() => reactivateRate(rate)}
                              sx={{ color: "#16794A", "&:hover": { backgroundColor: "#E8F7EF" } }}
                            >
                              <RestoreRoundedIcon fontSize="small" />
                            </IconButton>
                          </Tooltip>
                        )}
                      </Stack>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </Box>

      <Dialog
        open={isDialogOpen}
        onClose={() => {
          setIsDialogOpen(false);
          setEditingRate(null);
        }}
        fullWidth
        maxWidth="sm"
      >
        <Box component="form" onSubmit={submitRate}>
          <DialogTitle>{editingRate ? "Edit shipping rate" : "Add shipping rate"}</DialogTitle>
          <DialogContent>
            <Stack spacing={2} sx={{ pt: 1 }}>
              <TextField
                label="State code"
                value={stateCode}
                onChange={(event) => setStateCode(event.target.value.toUpperCase())}
                required
                disabled={Boolean(editingRate)}
              />
              <TextField
                label="State name"
                value={stateName}
                onChange={(event) => setStateName(event.target.value)}
              />
              <TextField
                label="Shipping charge"
                type="number"
                value={shippingCharge}
                onChange={(event) => setShippingCharge(event.target.value)}
                required
                slotProps={{ htmlInput: { min: 0, step: 0.01 } }}
              />
            </Stack>
          </DialogContent>
          <DialogActions sx={{ px: 3, pb: 2 }}>
            <Button onClick={() => { setIsDialogOpen(false); setEditingRate(null); }}>Cancel</Button>
            <Button type="submit" variant="contained">
              {editingRate ? "Save changes" : "Add rate"}
            </Button>
          </DialogActions>
        </Box>
      </Dialog>

      <Dialog
        open={Boolean(rateToDeactivate)}
        onClose={() => {
          setRateToDeactivate(null);
          setDeleteConfirmationText("");
        }}
      >
        <DialogTitle>Deactivate shipping rate?</DialogTitle>
        <DialogContent>
          <Stack spacing={2}>
            <Typography>
              {rateToDeactivate?.stateCode} will no longer be offered at checkout.
            </Typography>
            <TextField
              autoFocus
              label="Type DELETE to confirm"
              value={deleteConfirmationText}
              onChange={(event) => setDeleteConfirmationText(event.target.value)}
              fullWidth
            />
          </Stack>
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button onClick={() => { setRateToDeactivate(null); setDeleteConfirmationText(""); }}>
            Cancel
          </Button>
          <Button
            color="error"
            variant="contained"
            startIcon={<DeleteOutlineRoundedIcon />}
            onClick={deactivateRate}
            disabled={deleteConfirmationText.trim().toUpperCase() !== "DELETE"}
          >
            Deactivate rate
          </Button>
        </DialogActions>
      </Dialog>
    </>
  );
}
