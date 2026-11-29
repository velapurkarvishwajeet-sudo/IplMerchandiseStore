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
  FormControlLabel,
  IconButton,
  MenuItem,
  Stack,
  Switch,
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
  createProduct,
  deactivateProduct,
  getAllAdminProducts,
  updateProduct,
} from "./adminApi";
import type { Franchise, Product, ProductVariant } from "./adminApi";
import type { AdminTabProps } from "./adminTabTypes";

interface ProductVariantForm {
  id: string;
  sku: string;
  size: string;
  editionSize: string;
  isActive: boolean;
}

interface ProductsAdminTabProps extends AdminTabProps {
  franchises: Franchise[];
}

const productTypes = ["Jersey", "Cap", "Flag", "Signed Photograph", "Other"];

function toUpdateRequest(product: Product, isActive = product.isActive) {
  return {
    name: product.name,
    description: product.description,
    imageUrl: product.imageUrl,
    productType: product.productType,
    price: product.price,
    isActive,
    variants: product.variants.map((variant) => ({
      id: variant.id,
      sku: variant.sku,
      size: variant.size,
      editionSize: variant.editionSize,
      isActive: variant.isActive,
    })),
  };
}

function makeVariantForm(variant?: ProductVariant): ProductVariantForm {
  return {
    id: variant?.id ?? crypto.randomUUID(),
    sku: variant?.sku ?? "",
    size: variant?.size ?? "",
    editionSize: variant?.editionSize?.toString() ?? "",
    isActive: variant?.isActive ?? true,
  };
}

export default function ProductsAdminTab({
  franchises,
  runAction,
  setError,
}: ProductsAdminTabProps) {
  const [products, setProducts] = useState<Product[]>([]);
  const [search, setSearch] = useState("");
  const [franchiseFilterId, setFranchiseFilterId] = useState("");
  const [statusFilter, setStatusFilter] = useState<"all" | "active" | "inactive">("all");
  const [editingProduct, setEditingProduct] = useState<Product | null>(null);
  const [isDialogOpen, setIsDialogOpen] = useState(false);
  const [productToDeactivate, setProductToDeactivate] = useState<Product | null>(null);
  const [deleteConfirmationText, setDeleteConfirmationText] = useState("");
  const [franchiseId, setFranchiseId] = useState("");
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [imageUrl, setImageUrl] = useState("");
  const [productType, setProductType] = useState("Jersey");
  const [price, setPrice] = useState("2999");
  const [isActive, setIsActive] = useState(true);
  const [variants, setVariants] = useState<ProductVariantForm[]>([]);

  const loadProducts = async () => setProducts(await getAllAdminProducts());

  useEffect(() => {
    let isCurrent = true;
    void getAllAdminProducts()
      .then((items) => {
        if (isCurrent) setProducts(items);
      })
      .catch((loadError: unknown) => {
        if (isCurrent)
          setError(loadError instanceof Error ? loadError.message : "Unable to load products.");
      });

    return () => {
      isCurrent = false;
    };
  }, [setError]);

  const activeFranchises = useMemo(
    () => franchises.filter((franchise) => franchise.isActive),
    [franchises],
  );
  const selectedFranchiseId = useMemo(
    () =>
      franchiseFilterId === "all"
        ? "all"
        : activeFranchises.find((franchise) => franchise.id === franchiseFilterId)?.id ??
          activeFranchises[0]?.id ??
          "all",
    [activeFranchises, franchiseFilterId],
  );

  const visibleProducts = useMemo(() => {
    const normalizedSearch = search.trim().toLowerCase();
    return products.filter((product) => {
      const franchiseName =
        franchises.find((franchise) => franchise.id === product.franchiseId)?.name ?? "";
      const matchesSearch =
        !normalizedSearch ||
        product.name.toLowerCase().includes(normalizedSearch) ||
        product.productType.toLowerCase().includes(normalizedSearch) ||
        franchiseName.toLowerCase().includes(normalizedSearch) ||
        product.variants.some((variant) =>
          variant.sku.toLowerCase().includes(normalizedSearch),
        );
      const matchesStatus =
        statusFilter === "all" ||
        (statusFilter === "active" && product.isActive) ||
        (statusFilter === "inactive" && !product.isActive);
      const matchesFranchise =
        !selectedFranchiseId ||
        selectedFranchiseId === "all" ||
        product.franchiseId === selectedFranchiseId;
      return matchesFranchise && matchesSearch && matchesStatus;
    });
  }, [franchises, products, search, selectedFranchiseId, statusFilter]);

  const availableProductTypes =
    editingProduct &&
    !productTypes.some((type) => type.toLowerCase() === editingProduct.productType.toLowerCase())
      ? [...productTypes, editingProduct.productType]
      : productTypes;

  const openCreator = () => {
    setEditingProduct(null);
    setFranchiseId(
      franchises.find((franchise) => franchise.id === selectedFranchiseId && franchise.isActive)?.id ??
      franchises.find((franchise) => franchise.isActive)?.id ??
      "",
    );
    setName("");
    setDescription("");
    setImageUrl("");
    setProductType("Jersey");
    setPrice("2999");
    setIsActive(true);
    setVariants([makeVariantForm()]);
    setIsDialogOpen(true);
  };

  const openEditor = (product: Product) => {
    setEditingProduct(product);
    setFranchiseId(product.franchiseId);
    setName(product.name);
    setDescription(product.description ?? "");
    setImageUrl(product.imageUrl ?? "");
    setProductType(product.productType);
    setPrice(String(product.price));
    setIsActive(product.isActive);
    setVariants(product.variants.map((variant) => makeVariantForm(variant)));
    setIsDialogOpen(true);
  };

  const submitProduct = (event: FormEvent) => {
    event.preventDefault();
    if (!franchiseId) {
      setError("Select a franchise before saving the product.");
      return;
    }
    if (!variants.length || variants.some((variant) => !variant.sku.trim())) {
      setError("Every product must have at least one variant with a SKU.");
      return;
    }

    const request = {
      name: name.trim(),
      description: description.trim() || null,
      imageUrl: imageUrl.trim() || null,
      productType,
      price: Number(price),
      isActive,
      variants: variants.map((variant) => ({
        id: variant.id,
        sku: variant.sku.trim(),
        size: variant.size.trim() || null,
        editionSize: variant.editionSize ? Number(variant.editionSize) : null,
        isActive: variant.isActive,
      })),
    };

    if (editingProduct) {
      if (!editingProduct.etag) {
        setError("This product is missing its ETag. Reload the product list before editing.");
        return;
      }
      void runAction(
        async () => {
          await updateProduct(
            editingProduct.franchiseId,
            editingProduct.id,
            request,
            editingProduct.etag!,
          );
          setIsDialogOpen(false);
          setEditingProduct(null);
        },
        "Product updated.",
        loadProducts,
      );
      return;
    }

    void runAction(
      async () => {
        await createProduct({ ...request, franchiseId });
        setIsDialogOpen(false);
      },
      "Product created.",
      loadProducts,
    );
  };

  const reactivateProduct = (product: Product) => {
    if (!product.etag) {
      setError("This product is missing its ETag. Reload the product list before reactivating it.");
      return;
    }
    void runAction(
      () => updateProduct(
        product.franchiseId,
        product.id,
        toUpdateRequest(product, true),
        product.etag!,
      ),
      "Product reactivated.",
      loadProducts,
    );
  };

  const confirmDeactivation = () => {
    if (!productToDeactivate || deleteConfirmationText.trim().toUpperCase() !== "DELETE")
      return;
    if (!productToDeactivate.etag) {
      setError("This product is missing its ETag. Reload the product list before deactivating it.");
      return;
    }
    const product = productToDeactivate;
    void runAction(
      () => deactivateProduct(product.franchiseId, product.id, product.etag!),
      "Product deactivated. Its inventory and order history are preserved.",
      loadProducts,
    );
    setProductToDeactivate(null);
    setDeleteConfirmationText("");
  };

  const panelSx = {
    p: { xs: 2, md: 3 },
    borderRadius: 3,
    backgroundColor: "#FFFFFF",
    border: "1px solid #EAECF0",
    boxShadow: "0 10px 30px rgba(15, 23, 42, 0.04)",
  };

  return (
    <>
      <Box sx={panelSx}>
        <Stack
          direction={{ xs: "column", md: "row" }}
          spacing={2}
          sx={{ alignItems: { xs: "stretch", md: "center" }, justifyContent: "space-between", mb: 2 }}
        >
          <Typography sx={{ fontSize: 20, fontWeight: 900, color: "#172033" }}>
            Products
          </Typography>
          <Stack
            direction={{ xs: "column", sm: "row" }}
            spacing={1.25}
            sx={{ alignItems: { xs: "stretch", sm: "center" } }}
          >
            <TextField
              select
              label="Franchise"
              value={selectedFranchiseId || "all"}
              onChange={(event) => setFranchiseFilterId(event.target.value)}
              size="small"
              sx={{ minWidth: 180 }}
            >
              <MenuItem value="all">All franchises</MenuItem>
              {activeFranchises.map((franchise) => (
                <MenuItem key={franchise.id} value={franchise.id}>
                  {franchise.name}
                </MenuItem>
              ))}
            </TextField>
            <TextField
              label="Search products"
              placeholder="Name, type, franchise or SKU"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              size="small"
              sx={{ minWidth: { sm: 245 } }}
              slotProps={{
                input: {
                  startAdornment: (
                    <SearchRoundedIcon fontSize="small" sx={{ mr: 1, color: "#788397" }} />
                  ),
                },
              }}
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
              {visibleProducts.length} of {products.length}
            </Typography>
            <Tooltip title="Create product">
              <IconButton
                aria-label="Create product"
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
        {products.length === 0 ? (
          <Typography sx={{ color: "#788397", py: 2 }}>No products found.</Typography>
        ) : visibleProducts.length === 0 ? (
          <Typography sx={{ color: "#788397", py: 3, textAlign: "center" }}>
            No products match the selected franchise and filters.
          </Typography>
        ) : (
          <TableContainer sx={{ overflowX: "auto", border: "1px solid #E8ECF3", borderRadius: 2 }}>
            <Table
              size="small"
              aria-label="All products"
              sx={{
                minWidth: 900,
                "& .MuiTableCell-root": { px: 2, py: 1.7, borderBottomColor: "#EDF0F5" },
              }}
            >
              <TableHead sx={{ backgroundColor: "#F4F6FA" }}>
                <TableRow>
                  {["Product", "Franchise", "Type", "Variants", "Price", "Status"].map((heading) => (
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
                {visibleProducts.map((product) => (
                  <TableRow
                    key={`${product.franchiseId}-${product.id}`}
                    hover
                    sx={{
                      "&:nth-of-type(even)": { backgroundColor: "#FAFBFD" },
                      "&:hover": { backgroundColor: "#EFF5FF !important" },
                      "&:last-child td": { borderBottom: 0 },
                    }}
                  >
                    <TableCell sx={{ color: "#172033", fontWeight: 800 }}>{product.name}</TableCell>
                    <TableCell>{franchises.find((item) => item.id === product.franchiseId)?.name ?? product.franchiseId}</TableCell>
                    <TableCell>{product.productType}</TableCell>
                    <TableCell>{product.variants.length}</TableCell>
                    <TableCell>₹{product.price.toFixed(2)}</TableCell>
                    <TableCell>
                      <Chip
                        label={product.isActive ? "Active" : "Inactive"}
                        size="small"
                        sx={{
                          backgroundColor: product.isActive ? "#E8F7EF" : "#F0F1F4",
                          color: product.isActive ? "#16794A" : "#596579",
                          fontWeight: 800,
                        }}
                      />
                    </TableCell>
                    <TableCell align="right">
                      <Stack direction="row" spacing={0.5} sx={{ justifyContent: "flex-end" }}>
                        <Tooltip title={`Edit ${product.name}`}>
                          <IconButton
                            aria-label={`Edit ${product.name}`}
                            size="small"
                            onClick={() => openEditor(product)}
                            sx={{ color: "#2857A4", "&:hover": { backgroundColor: "#E8F0FF" } }}
                          >
                            <EditRoundedIcon fontSize="small" />
                          </IconButton>
                        </Tooltip>
                        {product.isActive ? (
                          <Tooltip title={`Delete ${product.name}`}>
                            <IconButton
                              aria-label={`Delete ${product.name}`}
                              size="small"
                              color="error"
                              onClick={() => {
                                setProductToDeactivate(product);
                                setDeleteConfirmationText("");
                              }}
                              sx={{ "&:hover": { backgroundColor: "#FDEBEC" } }}
                            >
                              <DeleteOutlineRoundedIcon fontSize="small" />
                            </IconButton>
                          </Tooltip>
                        ) : (
                          <Tooltip title={`Reactivate ${product.name}`}>
                            <IconButton
                              aria-label={`Reactivate ${product.name}`}
                              size="small"
                              onClick={() => reactivateProduct(product)}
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
          setEditingProduct(null);
        }}
        fullWidth
        maxWidth="md"
      >
        <Box component="form" onSubmit={submitProduct}>
          <DialogTitle>{editingProduct ? "Edit product" : "Create product"}</DialogTitle>
          <DialogContent>
            <Stack spacing={2} sx={{ pt: 1 }}>
              {editingProduct ? (
                <TextField
                  label="Franchise"
                  value={franchises.find((franchise) => franchise.id === franchiseId)?.name ?? franchiseId}
                  disabled
                />
              ) : (
                <TextField
                  select
                  label="Franchise"
                  value={franchiseId}
                  onChange={(event) => setFranchiseId(event.target.value)}
                  required
                >
                  {franchises.filter((franchise) => franchise.isActive).map((franchise) => (
                    <MenuItem key={franchise.id} value={franchise.id}>{franchise.name}</MenuItem>
                  ))}
                </TextField>
              )}
              <TextField label="Product name" value={name} onChange={(event) => setName(event.target.value)} required />
              <TextField
                select
                label="Product type"
                value={productType}
                onChange={(event) => setProductType(event.target.value)}
              >
                {availableProductTypes.map((type) => <MenuItem key={type} value={type}>{type}</MenuItem>)}
              </TextField>
              <TextField
                label="Description"
                value={description}
                onChange={(event) => setDescription(event.target.value)}
                multiline
                minRows={2}
              />
              <TextField
                label="Image URL"
                type="url"
                value={imageUrl}
                onChange={(event) => setImageUrl(event.target.value)}
              />
              <TextField
                label="Price"
                type="number"
                value={price}
                onChange={(event) => setPrice(event.target.value)}
                required
                slotProps={{ htmlInput: { min: 0.01, step: 0.01 } }}
              />
              <FormControlLabel
                control={<Switch checked={isActive} onChange={(event) => setIsActive(event.target.checked)} />}
                label={isActive ? "Active product" : "Inactive product"}
              />
              <Divider />
              <Stack direction="row" sx={{ alignItems: "center", justifyContent: "space-between" }}>
                <Typography sx={{ fontWeight: 800 }}>Variants</Typography>
                <Tooltip title="Add variant">
                  <IconButton
                    aria-label="Add variant"
                    onClick={() => setVariants((current) => [...current, makeVariantForm()])}
                    sx={{ color: "#2857A4", "&:hover": { backgroundColor: "#E8F0FF" } }}
                  >
                    <AddRoundedIcon />
                  </IconButton>
                </Tooltip>
              </Stack>
              {variants.map((variant, index) => {
                const isPersisted = Boolean(
                  editingProduct?.variants.some((item) => item.id === variant.id),
                );
                return (
                  <Stack
                    key={variant.id}
                    direction={{ xs: "column", md: "row" }}
                    spacing={1}
                    sx={{ alignItems: { md: "center" }, p: 1.25, border: "1px solid #E8ECF3", borderRadius: 2 }}
                  >
                    <TextField
                      label="SKU"
                      value={variant.sku}
                      onChange={(event) => setVariants((current) => current.map((item, itemIndex) =>
                        itemIndex === index ? { ...item, sku: event.target.value } : item))}
                      required
                      size="small"
                    />
                    <TextField
                      label="Size"
                      value={variant.size}
                      onChange={(event) => setVariants((current) => current.map((item, itemIndex) =>
                        itemIndex === index ? { ...item, size: event.target.value } : item))}
                      size="small"
                    />
                    <TextField
                      label="Edition size"
                      type="number"
                      value={variant.editionSize}
                      onChange={(event) => setVariants((current) => current.map((item, itemIndex) =>
                        itemIndex === index ? { ...item, editionSize: event.target.value } : item))}
                      slotProps={{ htmlInput: { min: 1, step: 1 } }}
                      size="small"
                    />
                    <FormControlLabel
                      control={
                        <Switch
                          checked={variant.isActive}
                          onChange={(event) => setVariants((current) => current.map((item, itemIndex) =>
                            itemIndex === index ? { ...item, isActive: event.target.checked } : item))}
                        />
                      }
                      label={variant.isActive ? "Active" : "Inactive"}
                    />
                    {!isPersisted && (
                      <Tooltip title="Remove unsaved variant">
                        <span>
                          <IconButton
                            aria-label={`Remove variant ${index + 1}`}
                            disabled={variants.length === 1}
                            onClick={() => setVariants((current) => current.filter((item) => item.id !== variant.id))}
                            color="error"
                            size="small"
                          >
                            <DeleteOutlineRoundedIcon fontSize="small" />
                          </IconButton>
                        </span>
                      </Tooltip>
                    )}
                  </Stack>
                );
              })}
            </Stack>
          </DialogContent>
          <DialogActions sx={{ px: 3, pb: 2 }}>
            <Button onClick={() => { setIsDialogOpen(false); setEditingProduct(null); }}>
              Cancel
            </Button>
            <Button type="submit" variant="contained">
              {editingProduct ? "Save changes" : "Create product"}
            </Button>
          </DialogActions>
        </Box>
      </Dialog>

      <Dialog
        open={Boolean(productToDeactivate)}
        onClose={() => {
          setProductToDeactivate(null);
          setDeleteConfirmationText("");
        }}
      >
        <DialogTitle>Deactivate product?</DialogTitle>
        <DialogContent>
          <Stack spacing={2}>
            <Typography>
              {productToDeactivate?.name} will be hidden from the storefront. Its inventory and order history will be preserved.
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
          <Button onClick={() => { setProductToDeactivate(null); setDeleteConfirmationText(""); }}>
            Cancel
          </Button>
          <Button
            color="error"
            variant="contained"
            startIcon={<DeleteOutlineRoundedIcon />}
            onClick={confirmDeactivation}
            disabled={deleteConfirmationText.trim().toUpperCase() !== "DELETE"}
          >
            Deactivate product
          </Button>
        </DialogActions>
      </Dialog>
    </>
  );
}
