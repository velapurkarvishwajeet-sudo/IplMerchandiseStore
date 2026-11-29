import { useCallback, useEffect, useState } from "react";
import type { FormEvent } from "react";
import {
  Alert,
  Box,
  Button,
  Chip,
  Container,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  IconButton,
  InputAdornment,
  MenuItem,
  Stack,
  Tab,
  Tabs,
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
import GroupsRoundedIcon from "@mui/icons-material/GroupsRounded";
import Inventory2RoundedIcon from "@mui/icons-material/Inventory2Rounded";
import InventoryRoundedIcon from "@mui/icons-material/InventoryRounded";
import LocalShippingRoundedIcon from "@mui/icons-material/LocalShippingRounded";
import ReceiptLongRoundedIcon from "@mui/icons-material/ReceiptLongRounded";

import {
  createFranchise,
  deactivateFranchise,
  getAdminFranchisePage,
  getFranchises,
  updateFranchise,
} from "./adminApi";
import type { Franchise } from "./adminApi";
import type { AdminActionRunner } from "./adminTabTypes";
import InventoryAdminTab from "./InventoryAdminTab";
import OrdersAdminTab from "./OrdersAdminTab";
import ProductsAdminTab from "./ProductsAdminTab";
import ShippingRatesAdminTab from "./ShippingRatesAdminTab";
import AdminTablePagination from "./AdminTablePagination";
import useAdminCursorTable from "./useAdminCursorTable";

export default function AdminPage() {
  const [tab, setTab] = useState(0);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [franchises, setFranchises] = useState<Franchise[]>([]);

  const [franchiseName, setFranchiseName] = useState("");
  const [franchiseCode, setFranchiseCode] = useState("");
  const [franchiseDescription, setFranchiseDescription] = useState("");
  const [franchiseLogoUrl, setFranchiseLogoUrl] = useState("");
  const [editingFranchise, setEditingFranchise] = useState<Franchise | null>(null);
  const [isFranchiseDialogOpen, setIsFranchiseDialogOpen] = useState(false);
  const [franchiseToDeactivate, setFranchiseToDeactivate] =
    useState<Franchise | null>(null);
  const [deleteConfirmationText, setDeleteConfirmationText] = useState("");
  const [franchiseSearch, setFranchiseSearch] = useState("");
  const [appliedFranchiseSearch, setAppliedFranchiseSearch] = useState("");
  const [franchiseStatusFilter, setFranchiseStatusFilter] =
    useState<"all" | "active" | "inactive">("all");

  useEffect(() => {
    const timer = window.setTimeout(
      () => setAppliedFranchiseSearch(franchiseSearch.trim()),
      300,
    );
    return () => window.clearTimeout(timer);
  }, [franchiseSearch]);

  const fetchFranchisePage = useCallback(
    (pageSize: number, continuationToken: string | null) =>
      getAdminFranchisePage({
        pageSize,
        continuationToken,
        search: appliedFranchiseSearch,
        isActive: franchiseStatusFilter === "all"
          ? null
          : franchiseStatusFilter === "active",
      }),
    [appliedFranchiseSearch, franchiseStatusFilter],
  );
  const franchiseTable = useAdminCursorTable(fetchFranchisePage, setError);
  const refreshFranchisePage = franchiseTable.refresh;

  const loadFranchises = useCallback(async () => {
    setFranchises(await getFranchises());
    await refreshFranchisePage();
  }, [refreshFranchisePage]);

  useEffect(() => {
    let isCurrent = true;
    void getFranchises()
      .then((items) => {
        if (isCurrent) setFranchises(items);
      })
      .catch((loadError: unknown) => {
        if (isCurrent)
          setError(loadError instanceof Error ? loadError.message : "Unable to load franchises.");
      });

    return () => {
      isCurrent = false;
    };
  }, []);

  const runAction: AdminActionRunner = async (action, successMessage, refresh) => {
    setError("");
    setSuccess("");
    try {
      await action();
      if (refresh) await refresh();
      setSuccess(successMessage);
    } catch (actionError: unknown) {
      setSuccess("");
      setError(actionError instanceof Error ? actionError.message : "Unable to complete action.");
    }
  };

  const submitFranchise = (event: FormEvent) => {
    event.preventDefault();
    if (!/^[A-Z]{2,5}$/.test(franchiseCode)) {
      setError("Franchise code must be 2–5 uppercase letters.");
      return;
    }

    const successMessage = editingFranchise ? "Franchise updated." : "Franchise created.";
    void runAction(
      async () => {
        if (editingFranchise) {
          await updateFranchise(editingFranchise.id, {
            name: franchiseName,
            code: franchiseCode,
            description: franchiseDescription || null,
            logoUrl: franchiseLogoUrl || null,
            isActive: editingFranchise.isActive,
          });
        } else {
          await createFranchise({
            name: franchiseName,
            code: franchiseCode,
            description: franchiseDescription || null,
            logoUrl: franchiseLogoUrl || null,
            isActive: true,
          });
        }

        setIsFranchiseDialogOpen(false);
        setEditingFranchise(null);
        setFranchiseName("");
        setFranchiseCode("");
        setFranchiseDescription("");
        setFranchiseLogoUrl("");
      },
      successMessage,
      loadFranchises,
    );
  };

  const openFranchiseCreator = () => {
    setEditingFranchise(null);
    setFranchiseName("");
    setFranchiseCode("");
    setFranchiseDescription("");
    setFranchiseLogoUrl("");
    setIsFranchiseDialogOpen(true);
  };

  const openFranchiseEditor = (franchise: Franchise) => {
    setEditingFranchise(franchise);
    setFranchiseName(franchise.name);
    setFranchiseCode(franchise.code);
    setFranchiseDescription(franchise.description ?? "");
    setFranchiseLogoUrl(franchise.logoUrl ?? "");
    setIsFranchiseDialogOpen(true);
  };

  const confirmFranchiseDeactivation = () => {
    if (
      !franchiseToDeactivate ||
      deleteConfirmationText.trim().toUpperCase() !== "DELETE"
    ) {
      return;
    }

    const franchise = franchiseToDeactivate;

    void runAction(
      async () => {
        await deactivateFranchise(franchise.id);
        setFranchiseToDeactivate(null);
        setDeleteConfirmationText("");
      },
      "Franchise deactivated. Its product and order records are preserved.",
      loadFranchises,
    );
  };

  const reactivateFranchise = (franchise: Franchise) => {
    void runAction(
      () => updateFranchise(franchise.id, {
        name: franchise.name,
        code: franchise.code,
        description: franchise.description,
        logoUrl: franchise.logoUrl,
        isActive: true,
      }),
      "Franchise reactivated.",
      loadFranchises,
    );
  };

  const visibleFranchises = franchiseTable.items;

  return (
    <Box sx={{ backgroundColor: "#F6F7F9", minHeight: "70vh" }}>
      <Container maxWidth="lg" sx={{ py: { xs: 2, md: 3 } }}>
        {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}
        {success && <Alert severity="success" sx={{ mb: 2 }}>{success}</Alert>}

        <Tabs
          value={tab}
          onChange={(_, value) => {
            setTab(value);
            setError("");
            setSuccess("");
          }}
          variant="scrollable"
          sx={{
            mb: 2,
            p: 0.75,
            minHeight: 56,
            borderRadius: 3,
            backgroundColor: "#E9EDF3",
            "& .MuiTabs-indicator": { display: "none" },
            "& .MuiTab-root": {
              minHeight: 44,
              minWidth: 112,
              px: 2.5,
              borderRadius: 2,
              color: "#596579",
              fontWeight: 800,
              textTransform: "none",
              transition: "background-color 160ms ease, color 160ms ease",
              "&:hover": {
                backgroundColor: "#FFFFFF",
                color: "#172033",
              },
              "&.Mui-selected": {
                backgroundColor: "#D92127",
                color: "#FFFFFF",
                boxShadow: "0 3px 8px rgba(217, 33, 39, 0.24)",
              },
              "&.Mui-selected:hover": {
                backgroundColor: "#BD1D23",
                color: "#FFFFFF",
              },
            },
          }}
        >
          <Tab label="Franchises" icon={<GroupsRoundedIcon />} iconPosition="start" />
          <Tab label="Products" icon={<Inventory2RoundedIcon />} iconPosition="start" />
          <Tab label="Inventory" icon={<InventoryRoundedIcon />} iconPosition="start" />
          <Tab label="Shipping" icon={<LocalShippingRoundedIcon />} iconPosition="start" />
          <Tab label="Orders" icon={<ReceiptLongRoundedIcon />} iconPosition="start" />
        </Tabs>

        {tab === 0 && (
          <Box sx={{ p: { xs: 2, md: 3 }, borderRadius: 3, backgroundColor: "#FFFFFF", border: "1px solid #EAECF0", boxShadow: "0 10px 30px rgba(15, 23, 42, 0.04)" }}>
            <Stack
              direction={{ xs: "column", md: "row" }}
              spacing={2}
              sx={{ alignItems: { xs: "stretch", md: "center" }, justifyContent: "space-between", mb: 2 }}
            >
              <Typography sx={{ fontSize: 20, fontWeight: 900, color: "#172033" }}>
                Franchises
              </Typography>
              <Stack
                direction={{ xs: "column", sm: "row" }}
                spacing={1.25}
                sx={{ alignItems: { xs: "stretch", sm: "center" } }}
              >
                <TextField
                  label="Search franchises"
                  placeholder="Name or code"
                  value={franchiseSearch}
                  onChange={(event) => setFranchiseSearch(event.target.value)}
                  size="small"
                  sx={{ minWidth: { sm: 220 } }}
                  slotProps={{
                    input: {
                      startAdornment: (
                        <InputAdornment position="start">
                          <SearchRoundedIcon fontSize="small" />
                        </InputAdornment>
                      ),
                    },
                  }}
                />
                <TextField
                  select
                  label="Status"
                  value={franchiseStatusFilter}
                  onChange={(event) => {
                    const nextFilter = event.target.value;
                    setFranchiseStatusFilter(
                      nextFilter === "active" || nextFilter === "inactive"
                        ? nextFilter
                        : "all",
                    );
                  }}
                  size="small"
                  sx={{ minWidth: 130 }}
                >
                  <MenuItem value="all">All statuses</MenuItem>
                  <MenuItem value="active">Active</MenuItem>
                  <MenuItem value="inactive">Inactive</MenuItem>
                </TextField>
                <Tooltip title="Create franchise">
                  <IconButton
                    aria-label="Create franchise"
                    onClick={openFranchiseCreator}
                    sx={{
                      width: 42,
                      height: 42,
                      color: "#FFFFFF",
                      backgroundColor: "#D92127",
                      boxShadow: "0 5px 12px rgba(217, 33, 39, 0.2)",
                      "&:hover": {
                        backgroundColor: "#B91C22",
                        boxShadow: "0 7px 16px rgba(217, 33, 39, 0.28)",
                        transform: "translateY(-1px)",
                      },
                    }}
                  >
                    <AddRoundedIcon />
                  </IconButton>
                </Tooltip>
              </Stack>
            </Stack>
            <Divider sx={{ mb: 1.5 }} />
            {visibleFranchises.length === 0 && !franchiseTable.isLoading ? (
              <Typography sx={{ color: "#788397", py: 2 }}>
                {appliedFranchiseSearch || franchiseStatusFilter !== "all"
                  ? "No franchises match your search and status filters."
                  : "No franchises found."}
              </Typography>
            ) : (
              <>
              <TableContainer
                sx={{
                  overflowX: "auto",
                  border: "1px solid #E8ECF3",
                  borderRadius: 2,
                }}
              >
                <Table
                  size="small"
                  aria-label="All franchises"
                  sx={{
                    minWidth: 760,
                    "& .MuiTableCell-root": {
                      px: 2,
                      py: 1.7,
                      borderBottomColor: "#EDF0F5",
                    },
                  }}
                >
                  <TableHead sx={{ backgroundColor: "#F4F6FA" }}>
                    <TableRow>
                      {["Franchise", "Code", "Description", "Status"].map((heading) => (
                        <TableCell
                          key={heading}
                          sx={{
                            color: "#596579",
                            fontSize: 11,
                            fontWeight: 900,
                            letterSpacing: 0.7,
                            textTransform: "uppercase",
                          }}
                        >
                          {heading}
                        </TableCell>
                      ))}
                      <TableCell align="right" />
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {visibleFranchises.map((franchise) => (
                      <TableRow
                        key={franchise.id}
                        hover
                        sx={{
                          transition: "background-color 160ms ease",
                          "&:nth-of-type(even)": {
                            backgroundColor: "#FAFBFD",
                          },
                          "&:hover": {
                            backgroundColor: "#EFF5FF !important",
                          },
                          "&:last-child td": { borderBottom: 0 },
                        }}
                      >
                        <TableCell sx={{ color: "#172033", fontWeight: 800 }}>
                          {franchise.name}
                        </TableCell>
                        <TableCell>
                          <Chip
                            label={franchise.code}
                            size="small"
                            sx={{
                              backgroundColor: "#EEF2F8",
                              color: "#344054",
                              fontWeight: 800,
                              letterSpacing: 0.4,
                            }}
                          />
                        </TableCell>
                        <TableCell sx={{ color: "#596579", maxWidth: 320 }}>
                          {franchise.description || "—"}
                        </TableCell>
                        <TableCell>
                          <Chip
                            label={franchise.isActive ? "Active" : "Inactive"}
                            size="small"
                            sx={{
                              backgroundColor: franchise.isActive
                                ? "#E8F7EF"
                                : "#F0F1F4",
                              color: franchise.isActive ? "#16794A" : "#596579",
                              fontWeight: 800,
                            }}
                          />
                        </TableCell>
                        <TableCell align="right">
                          <Stack
                            direction="row"
                            spacing={0.5}
                            sx={{ justifyContent: "flex-end" }}
                          >
                            <Tooltip title={`Edit ${franchise.name}`}>
                              <IconButton
                                aria-label={`Edit ${franchise.name}`}
                                size="small"
                                onClick={() => openFranchiseEditor(franchise)}
                                sx={{
                                  color: "#2857A4",
                                  "&:hover": { backgroundColor: "#E8F0FF" },
                                }}
                              >
                                <EditRoundedIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                            {franchise.isActive ? (
                              <Tooltip title={`Delete ${franchise.name}`}>
                                <IconButton
                                  aria-label={`Delete ${franchise.name}`}
                                  size="small"
                                  color="error"
                                  onClick={() => {
                                    setFranchiseToDeactivate(franchise);
                                    setDeleteConfirmationText("");
                                  }}
                                  sx={{ "&:hover": { backgroundColor: "#FDEBEC" } }}
                                >
                                  <DeleteOutlineRoundedIcon fontSize="small" />
                                </IconButton>
                              </Tooltip>
                            ) : (
                              <Tooltip title={`Reactivate ${franchise.name}`}>
                                <IconButton
                                  aria-label={`Reactivate ${franchise.name}`}
                                  size="small"
                                  onClick={() => reactivateFranchise(franchise)}
                                  sx={{
                                    color: "#16794A",
                                    "&:hover": { backgroundColor: "#E8F7EF" },
                                  }}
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
              <AdminTablePagination
                page={franchiseTable.page}
                pageSize={franchiseTable.pageSize}
                itemCount={visibleFranchises.length}
                hasNextPage={franchiseTable.hasNextPage}
                isLoading={franchiseTable.isLoading}
                onPageChange={franchiseTable.changePage}
                onPageSizeChange={franchiseTable.changePageSize}
              />
              </>
            )}
          </Box>
        )}

        {tab === 1 && (
          <ProductsAdminTab franchises={franchises} runAction={runAction} setError={setError} />
        )}
        {tab === 2 && (
          <InventoryAdminTab franchises={franchises} runAction={runAction} setError={setError} />
        )}
        {tab === 3 && (
          <ShippingRatesAdminTab runAction={runAction} setError={setError} />
        )}
        {tab === 4 && (
          <OrdersAdminTab runAction={runAction} setError={setError} />
        )}
      </Container>

      <Dialog
        open={isFranchiseDialogOpen}
        onClose={() => {
          setIsFranchiseDialogOpen(false);
          setEditingFranchise(null);
        }}
        fullWidth
        maxWidth="sm"
      >
        <Box component="form" onSubmit={submitFranchise}>
          <DialogTitle>
            {editingFranchise ? "Update franchise" : "Create franchise"}
          </DialogTitle>
          <DialogContent>
            <Stack spacing={2} sx={{ pt: 1 }}>
              <TextField
                label="Name"
                value={franchiseName}
                onChange={(event) => setFranchiseName(event.target.value)}
                required
              />
              <TextField
                label="Code"
                value={franchiseCode}
                onChange={(event) =>
                  setFranchiseCode(event.target.value.toUpperCase())
                }
                required
              />
              <TextField
                label="Description"
                value={franchiseDescription}
                onChange={(event) =>
                  setFranchiseDescription(event.target.value)
                }
                multiline
                minRows={2}
              />
              <TextField
                label="Logo URL"
                type="url"
                value={franchiseLogoUrl}
                onChange={(event) => setFranchiseLogoUrl(event.target.value)}
              />
            </Stack>
          </DialogContent>
          <DialogActions sx={{ px: 3, pb: 2 }}>
            <Button
              onClick={() => {
                setIsFranchiseDialogOpen(false);
                setEditingFranchise(null);
              }}
            >
              Cancel
            </Button>
            <Button type="submit" variant="contained">
              {editingFranchise ? "Save changes" : "Create franchise"}
            </Button>
          </DialogActions>
        </Box>
      </Dialog>

      <Dialog
        open={Boolean(franchiseToDeactivate)}
        onClose={() => {
          setFranchiseToDeactivate(null);
          setDeleteConfirmationText("");
        }}
      >
        <DialogTitle>Delete franchise?</DialogTitle>
        <DialogContent>
          <Stack spacing={2}>
            <Typography>
              {franchiseToDeactivate?.name} will be deactivated and removed from
              the storefront. Related products and orders will be preserved.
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
          <Button
            onClick={() => {
              setFranchiseToDeactivate(null);
              setDeleteConfirmationText("");
            }}
          >
            Cancel
          </Button>
          <Button
            color="error"
            variant="contained"
            startIcon={<DeleteOutlineRoundedIcon />}
            onClick={confirmFranchiseDeactivation}
            disabled={deleteConfirmationText.trim().toUpperCase() !== "DELETE"}
          >
            Delete franchise
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}
