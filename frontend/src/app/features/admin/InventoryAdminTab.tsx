import { useEffect, useMemo, useState } from "react";
import type { FormEvent } from "react";
import {
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Chip,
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
import SearchRoundedIcon from "@mui/icons-material/SearchRounded";
import TuneRoundedIcon from "@mui/icons-material/TuneRounded";

import { adjustInventory, getAllAdminProducts, getInventory } from "./adminApi";
import type { Franchise, Inventory, Product } from "./adminApi";
import type { AdminTabProps } from "./adminTabTypes";

interface InventoryAdminTabProps extends AdminTabProps {
  franchises: Franchise[];
}

export default function InventoryAdminTab({
  franchises,
  runAction,
  setError,
}: InventoryAdminTabProps) {
  const [franchiseId, setFranchiseId] = useState("");
  const [inventory, setInventory] = useState<Inventory[]>([]);
  const [products, setProducts] = useState<Product[]>([]);
  const [loadedFranchiseId, setLoadedFranchiseId] = useState("");
  const [search, setSearch] = useState("");
  const [recordToAdjust, setRecordToAdjust] = useState<Inventory | null>(null);
  const [onHandQuantity, setOnHandQuantity] = useState("0");
  const [changeReason, setChangeReason] = useState("4");
  const [remarks, setRemarks] = useState("");
  const [isConfirmingAdjustment, setIsConfirmingAdjustment] = useState(false);
  const [adjustmentConfirmationText, setAdjustmentConfirmationText] = useState("");

  const selectedFranchiseId =
    franchiseId ||
    franchises.find((franchise) => franchise.isActive)?.id ||
    franchises[0]?.id ||
    "";

  useEffect(() => {
    if (!selectedFranchiseId) {
      return;
    }

    let isCurrent = true;
    void getInventory(selectedFranchiseId)
      .then((items) => {
        if (isCurrent) {
          setInventory(items);
          setLoadedFranchiseId(selectedFranchiseId);
        }
      })
      .catch((loadError: unknown) => {
        if (isCurrent)
          setError(loadError instanceof Error ? loadError.message : "Unable to load inventory.");
      });

    return () => {
      isCurrent = false;
    };
  }, [selectedFranchiseId, setError]);

  useEffect(() => {
    let isCurrent = true;
    void getAllAdminProducts()
    .then((items) => {
      if (isCurrent) setProducts(items);
    })
    .catch((loadError: unknown) => {
      if (isCurrent)
        setError(loadError instanceof Error ? loadError.message : "Unable to load product names.");
    });

    return () => {
    isCurrent = false;
    };
  }, [setError]);

  const loadInventory = async () => {
    if (!selectedFranchiseId) return;
    setInventory(await getInventory(selectedFranchiseId));
    setLoadedFranchiseId(selectedFranchiseId);
  };

  const productsById = useMemo(
    () => new Map(
    products
      .filter((product) => product.franchiseId === selectedFranchiseId)
      .map((product) => [product.id, product]),
    ),
    [products, selectedFranchiseId],
  );
  const productName = (item: Inventory) =>
    productsById.get(item.productId)?.name ?? item.productId;
  const variantName = (item: Inventory) => {
    const variant = productsById.get(item.productId)?.variants.find(
    (candidate) => candidate.id === item.variantId,
    );
    if (!variant) return item.variantId;
    return [variant.size, variant.sku].filter(Boolean).join(" · ") || item.variantId;
  };

  const currentInventory = useMemo(
    () => loadedFranchiseId === selectedFranchiseId ? inventory : [],
    [inventory, loadedFranchiseId, selectedFranchiseId],
  );
  const visibleInventory = useMemo(() => {
    const normalizedSearch = search.trim().toLowerCase();
    return currentInventory.filter((item) => {
      const product = productsById.get(item.productId);
      const variant = product?.variants.find((candidate) => candidate.id === item.variantId);
      return !normalizedSearch || [
        item.productId,
        item.variantId,
        product?.name,
        product?.productType,
        variant?.size,
        variant?.sku,
      ].some((value) => value?.toLowerCase().includes(normalizedSearch));
    });
  },
  [currentInventory, productsById, search],
  );

  const openAdjustment = (record: Inventory) => {
    setRecordToAdjust(record);
    setOnHandQuantity(String(record.onHandQuantity));
    setChangeReason("4");
    setRemarks("");
    setIsConfirmingAdjustment(false);
    setAdjustmentConfirmationText("");
  };

  const submitAdjustment = (event: FormEvent) => {
    event.preventDefault();
    if (!recordToAdjust?.etag) {
      setError("This inventory record is missing its ETag. Reload inventory before adjusting it.");
      return;
    }
    if (
      onHandQuantity.trim() === "" ||
      !Number.isInteger(Number(onHandQuantity)) ||
      Number(onHandQuantity) < 0
    ) {
      setError("Enter a non-negative whole number for the on-hand quantity.");
      return;
    }

    setIsConfirmingAdjustment(true);
    setAdjustmentConfirmationText("");
  };

  const closeAdjustment = () => {
    setRecordToAdjust(null);
    setIsConfirmingAdjustment(false);
    setAdjustmentConfirmationText("");
  };

  const confirmAdjustment = (event: FormEvent) => {
    event.preventDefault();
    if (
      !recordToAdjust ||
      adjustmentConfirmationText.trim().toUpperCase() !== "ADJUST"
    ) {
      return;
    }
    if (!recordToAdjust.etag) {
      setError("This inventory record is missing its ETag. Reload inventory before adjusting it.");
      return;
    }

    const record = recordToAdjust;
    void runAction(
      async () => {
        await adjustInventory({
          franchiseId: record.franchiseId,
          productId: record.productId,
          variantId: record.variantId,
          onHandQuantity: Number(onHandQuantity),
          changeReason: Number(changeReason),
          remarks: remarks.trim() || null,
          referenceId: null,
        }, record.etag!);
        closeAdjustment();
      },
      "Inventory adjusted.",
      loadInventory,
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
            Inventory
          </Typography>
          <Stack
            direction={{ xs: "column", sm: "row" }}
            spacing={1.25}
            sx={{ alignItems: { xs: "stretch", sm: "center" } }}
          >
            <TextField
              select
              label="Franchise"
              size="small"
              value={selectedFranchiseId}
              onChange={(event) => setFranchiseId(event.target.value)}
              sx={{ minWidth: 220 }}
              disabled={!franchises.length}
            >
              {franchises.map((franchise) => (
                <MenuItem key={franchise.id} value={franchise.id}>
                  {franchise.name}
                </MenuItem>
              ))}
            </TextField>
            <TextField
              label="Search inventory"
              placeholder="Product, variant, or SKU"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              size="small"
              sx={{ minWidth: { sm: 220 } }}
              slotProps={{ input: { startAdornment: <SearchRoundedIcon fontSize="small" sx={{ mr: 1, color: "#788397" }} /> } }}
            />
            <Typography sx={{ fontSize: 13, color: "#788397" }}>
              {visibleInventory.length} of {currentInventory.length}
            </Typography>
          </Stack>
        </Stack>
        <Divider sx={{ mb: 1.5 }} />
        {!franchises.length ? (
          <Typography sx={{ color: "#788397", py: 2 }}>
            Create a franchise before managing inventory.
          </Typography>
        ) : selectedFranchiseId !== loadedFranchiseId ? (
          <Typography sx={{ color: "#788397", py: 2 }}>Loading inventory…</Typography>
        ) : currentInventory.length === 0 ? (
          <Typography sx={{ color: "#788397", py: 2 }}>
            No inventory records found for this franchise.
          </Typography>
        ) : visibleInventory.length === 0 ? (
          <Typography sx={{ color: "#788397", py: 3, textAlign: "center" }}>
            No inventory records match your search.
          </Typography>
        ) : (
          <TableContainer sx={{ overflowX: "auto", border: "1px solid #E8ECF3", borderRadius: 2 }}>
            <Table
              size="small"
              aria-label="Inventory records"
              sx={{
                minWidth: 900,
                "& .MuiTableCell-root": { px: 2, py: 1.7, borderBottomColor: "#EDF0F5" },
              }}
            >
              <TableHead sx={{ backgroundColor: "#F4F6FA" }}>
                <TableRow>
                  {["Product", "Variant", "On hand", "Reserved", "Sellable", "Updated"].map((heading) => (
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
                {visibleInventory.map((item) => (
                  <TableRow
                    key={item.id}
                    hover
                    sx={{
                      "&:nth-of-type(even)": { backgroundColor: "#FAFBFD" },
                      "&:hover": { backgroundColor: "#EFF5FF !important" },
                      "&:last-child td": { borderBottom: 0 },
                    }}
                  >
                    <TableCell sx={{ fontWeight: 700 }}>{productName(item)}</TableCell>
                    <TableCell>{variantName(item)}</TableCell>
                    <TableCell>{item.onHandQuantity}</TableCell>
                    <TableCell>{item.reservedQuantity}</TableCell>
                    <TableCell>
                      <Chip
                        label={item.sellableQuantity}
                        size="small"
                        sx={{
                          backgroundColor: item.sellableQuantity > 0 ? "#E8F7EF" : "#FDEBEC",
                          color: item.sellableQuantity > 0 ? "#16794A" : "#B42318",
                          fontWeight: 800,
                        }}
                      />
                    </TableCell>
                    <TableCell>{new Date(item.updatedAtUtc).toLocaleString()}</TableCell>
                    <TableCell align="right">
                      <Tooltip title={`Adjust stock for ${productName(item)}`}>
                        <IconButton
                          aria-label={`Adjust stock for ${productName(item)}`}
                          size="small"
                          onClick={() => openAdjustment(item)}
                          sx={{ color: "#2857A4", "&:hover": { backgroundColor: "#E8F0FF" } }}
                        >
                          <TuneRoundedIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </Box>

      <Dialog
        open={Boolean(recordToAdjust)}
        onClose={closeAdjustment}
        fullWidth
        maxWidth="sm"
      >
        {isConfirmingAdjustment ? (
          <Box component="form" onSubmit={confirmAdjustment}>
            <DialogTitle>Confirm inventory adjustment</DialogTitle>
            <DialogContent>
              <Stack spacing={2} sx={{ pt: 1 }}>
                <Typography>
                  Set on-hand quantity for <strong>{recordToAdjust ? productName(recordToAdjust) : ""}</strong>
                  {" · "}
                  {recordToAdjust ? variantName(recordToAdjust) : ""} from{" "}
                  <strong>{recordToAdjust?.onHandQuantity}</strong> to{" "}
                  <strong>{onHandQuantity}</strong>.
                </Typography>
                <Typography sx={{ color: "#596579", fontSize: 14 }}>
                  Reserved stock will remain unchanged. Type ADJUST to confirm this quantity change.
                </Typography>
                <TextField
                  label="Type ADJUST to confirm"
                  value={adjustmentConfirmationText}
                  onChange={(event) => setAdjustmentConfirmationText(event.target.value)}
                  autoComplete="off"
                />
              </Stack>
            </DialogContent>
            <DialogActions sx={{ px: 3, pb: 2 }}>
              <Button onClick={() => setIsConfirmingAdjustment(false)}>Back</Button>
              <Button onClick={closeAdjustment}>Cancel</Button>
              <Button
                type="submit"
                variant="contained"
                disabled={adjustmentConfirmationText.trim().toUpperCase() !== "ADJUST"}
              >
                Confirm adjustment
              </Button>
            </DialogActions>
          </Box>
        ) : (
          <Box component="form" onSubmit={submitAdjustment}>
            <DialogTitle>Adjust inventory</DialogTitle>
            <DialogContent>
              <Stack spacing={2} sx={{ pt: 1 }}>
                <TextField
                  label="Product"
                  value={recordToAdjust ? productName(recordToAdjust) : ""}
                  disabled
                />
                <TextField
                  label="Variant"
                  value={recordToAdjust ? variantName(recordToAdjust) : ""}
                  disabled
                />
                <TextField
                  label="On-hand quantity"
                  type="number"
                  value={onHandQuantity}
                  onChange={(event) => setOnHandQuantity(event.target.value)}
                  required
                  slotProps={{ htmlInput: { step: 1, min: 0, max: 1000000 } }}
                />
                <TextField
                  select
                  label="Change reason"
                  value={changeReason}
                  onChange={(event) => setChangeReason(event.target.value)}
                >
                  <MenuItem value="4">Manual adjustment</MenuItem>
                  <MenuItem value="1">Initial stock</MenuItem>
                  <MenuItem value="5">Damaged stock</MenuItem>
                  <MenuItem value="6">Stock reconciliation</MenuItem>
                </TextField>
                <TextField
                  label="Remarks"
                  value={remarks}
                  onChange={(event) => setRemarks(event.target.value)}
                  multiline
                  minRows={2}
                />
              </Stack>
            </DialogContent>
            <DialogActions sx={{ px: 3, pb: 2 }}>
              <Button onClick={closeAdjustment}>Cancel</Button>
              <Button type="submit" variant="contained">Review adjustment</Button>
            </DialogActions>
          </Box>
        )}
      </Dialog>
    </>
  );
}
