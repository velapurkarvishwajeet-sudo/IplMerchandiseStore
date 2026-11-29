import { useEffect, useRef, useState } from "react";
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
  TableSortLabel,
  TextField,
  Tooltip,
  Typography,
} from "@mui/material";
import InfoOutlinedIcon from "@mui/icons-material/InfoOutlined";
import SearchRoundedIcon from "@mui/icons-material/SearchRounded";
import SyncRoundedIcon from "@mui/icons-material/SyncRounded";
import UpdateRoundedIcon from "@mui/icons-material/UpdateRounded";

import {
  getAdminOrders,
  reconcileCheckouts,
  updateOrderStatus,
} from "./adminApi";
import type { AdminOrder } from "./adminApi";
import type { AdminTabProps } from "./adminTabTypes";

const orderStatuses = [
  "Pending",
  "Confirmed",
  "Processing",
  "Packed",
  "Shipped",
  "Delivered",
  "Cancelled",
];

const orderTableColumns = [
  { label: "Order", width: 210 },
  { label: "Customer", width: 140 },
  { label: "Placed", width: 145 },
  { label: "Total", width: 100 },
  { label: "Status", width: 110 },
] as const;

const orderTableMinWidth = 820;
const orderActionsColumnWidth = 115;

function getStatusLabel(status: number): string {
  return orderStatuses[status] ?? "Unknown";
}

function getNextStatus(status: number): number | null {
  return status >= 0 && status < 5 ? status + 1 : null;
}

interface OrdersAdminTabProps extends AdminTabProps {
  runAction: AdminTabProps["runAction"];
}

export default function OrdersAdminTab({
  runAction,
  setError,
}: OrdersAdminTabProps) {
  const [orders, setOrders] = useState<AdminOrder[]>([]);
  const [continuationToken, setContinuationToken] = useState<string | null>(null);
  const [search, setSearch] = useState("");
  const [customerFilter, setCustomerFilter] = useState("");
  const [statusFilter, setStatusFilter] = useState("all");
  const [sortDirection, setSortDirection] = useState<"asc" | "desc">("desc");
  const [isLoading, setIsLoading] = useState(false);
  const [selectedOrder, setSelectedOrder] = useState<AdminOrder | null>(null);
  const [orderToUpdate, setOrderToUpdate] = useState<AdminOrder | null>(null);
  const [nextStatus, setNextStatus] = useState("");
  const latestRequestId = useRef(0);

  const loadOrders = async (
    reset = true,
    searchQuery = search,
    selectedStatus = statusFilter,
    selectedCustomer = customerFilter,
    selectedSortDirection = sortDirection,
  ) => {
    const requestId = ++latestRequestId.current;
    setIsLoading(true);
    setError("");
    if (reset) {
      setOrders([]);
      setContinuationToken(null);
    }

    try {
      const page = await getAdminOrders({
        pageSize: 20,
        continuationToken: reset ? null : continuationToken,
        status: selectedStatus === "all" ? null : Number(selectedStatus),
        search: searchQuery,
        customer: selectedCustomer,
        sortDirection: selectedSortDirection,
      });
      if (requestId !== latestRequestId.current) return;
      setOrders((current) => reset ? page.items : [...current, ...page.items]);
      setContinuationToken(page.continuationToken);
    } finally {
      if (requestId === latestRequestId.current) setIsLoading(false);
    }
  };

  useEffect(() => {
    const requestId = ++latestRequestId.current;
    let isCurrent = true;
    void getAdminOrders({
      pageSize: 20,
      continuationToken: null,
      status: null,
      search: "",
      customer: "",
      sortDirection: "desc",
    })
      .then((page) => {
        if (!isCurrent || requestId !== latestRequestId.current) return;
        setOrders(page.items);
        setContinuationToken(page.continuationToken);
      })
      .catch((loadError: unknown) => {
        if (isCurrent && requestId === latestRequestId.current)
          setError(loadError instanceof Error ? loadError.message : "Unable to load orders.");
      });

    return () => {
      isCurrent = false;
    };
  }, [setError]);

  const applyFilters = (event?: FormEvent) => {
    event?.preventDefault();
    void loadOrders(true).catch((loadError: unknown) =>
      setError(loadError instanceof Error ? loadError.message : "Unable to load orders."),
    );
  };

  const changeStatusFilter = (nextStatus: string) => {
    setStatusFilter(nextStatus);
    void loadOrders(true, search, nextStatus, customerFilter, sortDirection).catch((loadError: unknown) =>
      setError(loadError instanceof Error ? loadError.message : "Unable to filter orders."),
    );
  };

  const changePlacedSort = () => {
    const nextDirection = sortDirection === "desc" ? "asc" : "desc";
    setSortDirection(nextDirection);
    void loadOrders(true, search, statusFilter, customerFilter, nextDirection).catch((loadError: unknown) =>
      setError(loadError instanceof Error ? loadError.message : "Unable to sort orders."),
    );
  };

  const openStatusEditor = (order: AdminOrder) => {
    setOrderToUpdate(order);
    setNextStatus(String(getNextStatus(order.status) ?? ""));
  };

  const submitStatus = (event: FormEvent) => {
    event.preventDefault();
    if (!orderToUpdate || nextStatus === "") return;
    const order = orderToUpdate;
    void runAction(
      async () => {
        await updateOrderStatus(order.customerId, order.id, Number(nextStatus));
        setOrderToUpdate(null);
      },
      "Order status updated.",
      () => loadOrders(true),
    );
  };

  const reconcile = () => {
    void runAction(
      () => reconcileCheckouts(),
      "Checkout reconciliation completed.",
      () => loadOrders(true),
    );
  };

  const reconcileShipmentInventory = (order: AdminOrder) => {
    void runAction(
      () => updateOrderStatus(order.customerId, order.id, order.status),
      "Shipment inventory reconciled.",
      () => loadOrders(true),
    );
  };

  return (
    <>
      <Box
        sx={{
          p: { xs: 1.5, md: 2 },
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
            Orders
          </Typography>
          <Stack
            component="form"
            onSubmit={applyFilters}
            direction={{ xs: "column", sm: "row" }}
            spacing={1.25}
            sx={{ alignItems: { xs: "stretch", sm: "center" } }}
          >
            <TextField
              label="Search orders"
              placeholder="Order number or customer ID"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              size="small"
              sx={{ minWidth: { sm: 250 } }}
            />
            <TextField
              label="Customer"
              placeholder="Name or ID"
              value={customerFilter}
              onChange={(event) => setCustomerFilter(event.target.value)}
              size="small"
              sx={{ minWidth: { sm: 190 } }}
            />
            <TextField
              select
              label="Status"
              value={statusFilter}
              onChange={(event) => changeStatusFilter(event.target.value)}
              size="small"
              sx={{ minWidth: 150 }}
            >
              <MenuItem value="all">All statuses</MenuItem>
              {orderStatuses.map((status, index) => (
                <MenuItem key={status} value={String(index)}>{status}</MenuItem>
              ))}
            </TextField>
            <Tooltip title="Apply order filters">
              <IconButton
                aria-label="Apply order filters"
                type="submit"
                sx={{ color: "#2857A4", border: "1px solid #D0D9E8", "&:hover": { backgroundColor: "#E8F0FF" } }}
              >
                <SearchRoundedIcon />
              </IconButton>
            </Tooltip>
            <Tooltip title="Reconcile checkouts">
              <IconButton
                aria-label="Reconcile checkouts"
                type="button"
                onClick={reconcile}
                sx={{
                  width: 42,
                  height: 42,
                  color: "#FFFFFF",
                  backgroundColor: "#D92127",
                  "&:hover": { backgroundColor: "#B91C22" },
                }}
              >
                <SyncRoundedIcon />
              </IconButton>
            </Tooltip>
          </Stack>
        </Stack>
        <Divider sx={{ mb: 1.5 }} />
        {orders.length === 0 && !isLoading ? (
          <Typography sx={{ color: "#788397", py: 2 }}>No orders found.</Typography>
        ) : (
          <>
            <TableContainer sx={{ overflowX: "auto", border: "1px solid #E8ECF3", borderRadius: 2 }}>
              <Table
                size="small"
                aria-label="All customer orders"
                sx={{
                  minWidth: orderTableMinWidth,
                  tableLayout: "fixed",
                  "& .MuiTableCell-root": { px: 1.5, py: 1.2, borderBottomColor: "#EDF0F5" },
                }}
              >
                <TableHead sx={{ backgroundColor: "#F4F6FA" }}>
                  <TableRow>
                    {orderTableColumns.map((column) => (
                      <TableCell
                        key={column.label}
                        sortDirection={column.label === "Placed" ? sortDirection : false}
                        sx={{ width: column.width, color: "#596579", fontSize: 11, fontWeight: 900, letterSpacing: 0.7, textTransform: "uppercase" }}
                      >
                        {column.label === "Placed" ? (
                          <TableSortLabel
                            active
                            direction={sortDirection}
                            onClick={changePlacedSort}
                          >
                            {column.label}
                          </TableSortLabel>
                        ) : column.label}
                      </TableCell>
                    ))}
                    <TableCell align="right" sx={{ width: orderActionsColumnWidth }} />
                  </TableRow>
                </TableHead>
                <TableBody>
                  {orders.map((order) => {
                    const next = getNextStatus(order.status);
                    return (
                      <TableRow
                        key={order.id}
                        hover
                        sx={{
                          "&:nth-of-type(even)": { backgroundColor: "#FAFBFD" },
                          "&:hover": { backgroundColor: "#EFF5FF !important" },
                          "&:last-child td": { borderBottom: 0 },
                        }}
                      >
                        <TableCell
                          title={order.orderNumber}
                          sx={{
                            width: orderTableColumns[0].width,
                            maxWidth: orderTableColumns[0].width,
                            overflowWrap: "anywhere",
                            whiteSpace: "normal",
                            fontSize: 12,
                            fontWeight: 800,
                          }}
                        >
                          {order.orderNumber}
                        </TableCell>
                        <TableCell sx={{ width: orderTableColumns[1].width }}>
                          {order.shippingAddress.recipientName}
                        </TableCell>
                        <TableCell>{new Date(order.createdAtUtc).toLocaleString()}</TableCell>
                        <TableCell>₹{order.grandTotal.toFixed(2)}</TableCell>
                        <TableCell>
                          <Chip
                            label={getStatusLabel(order.status)}
                            size="small"
                            sx={{
                              backgroundColor: order.status === 6 ? "#FDEBEC" : "#E8F0FF",
                              color: order.status === 6 ? "#B42318" : "#2857A4",
                              fontWeight: 800,
                            }}
                          />
                        </TableCell>
                        <TableCell align="right">
                          <Stack direction="row" spacing={0.5} sx={{ justifyContent: "flex-end" }}>
                            <Tooltip title={`View order ${order.orderNumber}`}>
                              <IconButton
                                aria-label={`View order ${order.orderNumber}`}
                                size="small"
                                onClick={() => setSelectedOrder(order)}
                                sx={{ color: "#2857A4", "&:hover": { backgroundColor: "#E8F0FF" } }}
                              >
                                <InfoOutlinedIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                            {next !== null && (
                              <Tooltip title={`Update ${order.orderNumber} status`}>
                                <IconButton
                                  aria-label={`Update ${order.orderNumber} status`}
                                  size="small"
                                  onClick={() => openStatusEditor(order)}
                                  sx={{ color: "#16794A", "&:hover": { backgroundColor: "#E8F7EF" } }}
                                >
                                  <UpdateRoundedIcon fontSize="small" />
                                </IconButton>
                              </Tooltip>
                            )}
                            {order.status === 4 || order.status === 5 ? (
                              <Tooltip title={`Reconcile inventory for ${order.orderNumber}`}>
                                <IconButton
                                  aria-label={`Reconcile inventory for ${order.orderNumber}`}
                                  size="small"
                                  onClick={() => reconcileShipmentInventory(order)}
                                  sx={{ color: "#7A4E00", "&:hover": { backgroundColor: "#FFF4D6" } }}
                                >
                                  <SyncRoundedIcon fontSize="small" />
                                </IconButton>
                              </Tooltip>
                            ) : null}
                          </Stack>
                        </TableCell>
                      </TableRow>
                    );
                  })}
                  {isLoading && (
                    <TableRow>
                      <TableCell colSpan={7}>Loading orders…</TableCell>
                    </TableRow>
                  )}
                </TableBody>
              </Table>
            </TableContainer>
            {continuationToken && (
              <Stack sx={{ alignItems: "center", mt: 2 }}>
                <Button
                  onClick={() => void loadOrders(false).catch((loadError: unknown) =>
                    setError(loadError instanceof Error ? loadError.message : "Unable to load more orders."))}
                  disabled={isLoading}
                >
                  {isLoading ? "Loading…" : "Load more"}
                </Button>
              </Stack>
            )}
          </>
        )}
      </Box>

      <Dialog
        open={Boolean(selectedOrder)}
        onClose={() => setSelectedOrder(null)}
        fullWidth
        maxWidth="md"
      >
        <DialogTitle>Order details</DialogTitle>
        <DialogContent>
          {selectedOrder && (
            <Stack spacing={2} sx={{ pt: 1 }}>
              <Typography><strong>Order:</strong> {selectedOrder.orderNumber}</Typography>
              <Typography><strong>Customer:</strong> {selectedOrder.shippingAddress.recipientName}</Typography>
              <Typography><strong>Status:</strong> {getStatusLabel(selectedOrder.status)}</Typography>
              <Typography>
                <strong>Delivery address:</strong>{" "}
                {[
                  selectedOrder.shippingAddress.recipientName,
                  selectedOrder.shippingAddress.addressLine1,
                  selectedOrder.shippingAddress.addressLine2,
                  selectedOrder.shippingAddress.city,
                  selectedOrder.shippingAddress.stateCode,
                  selectedOrder.shippingAddress.postalCode,
                ].filter(Boolean).join(", ")}
              </Typography>
              <Typography sx={{ fontWeight: 800 }}>Items</Typography>
              {selectedOrder.items.map((item) => (
                <Typography key={item.id}>
                  {item.productName} · {item.size} · {item.quantity} × ₹{item.unitPrice.toFixed(2)}
                </Typography>
              ))}
              <Typography sx={{ fontWeight: 800 }}>Status history</Typography>
              {selectedOrder.statusHistory.map((entry) => (
                <Typography key={entry.id} sx={{ color: "#596579", fontSize: 14 }}>
                  {getStatusLabel(entry.newStatus)} — {new Date(entry.changedAtUtc).toLocaleString()}
                  {entry.remarks ? ` · ${entry.remarks}` : ""}
                </Typography>
              ))}
            </Stack>
          )}
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button onClick={() => setSelectedOrder(null)}>Close</Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={Boolean(orderToUpdate)}
        onClose={() => setOrderToUpdate(null)}
        fullWidth
        maxWidth="sm"
      >
        <Box component="form" onSubmit={submitStatus}>
          <DialogTitle>Update order status</DialogTitle>
          <DialogContent>
            <Stack spacing={2} sx={{ pt: 1 }}>
              <Typography>
                {orderToUpdate?.orderNumber}: {orderToUpdate ? getStatusLabel(orderToUpdate.status) : ""}
              </Typography>
              <TextField
                select
                label="Next status"
                value={nextStatus}
                onChange={(event) => setNextStatus(event.target.value)}
                required
              >
                {nextStatus && (
                  <MenuItem value={nextStatus}>{getStatusLabel(Number(nextStatus))}</MenuItem>
                )}
              </TextField>
            </Stack>
          </DialogContent>
          <DialogActions sx={{ px: 3, pb: 2 }}>
            <Button onClick={() => setOrderToUpdate(null)}>Cancel</Button>
            <Button type="submit" variant="contained">Save status</Button>
          </DialogActions>
        </Box>
      </Dialog>
    </>
  );
}
