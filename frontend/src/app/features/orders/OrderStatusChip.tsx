import { Chip } from "@mui/material";
import { getOrderStatusStyle } from "./orderStatus";

interface OrderStatusChipProps {
  status: number;
}

export default function OrderStatusChip({ status }: OrderStatusChipProps) {
  const style = getOrderStatusStyle(status);

  return (
    <Chip
      aria-label={`Order status: ${style.label}`}
      label={style.label}
      size="small"
      sx={{
        minWidth: 112,
        maxWidth: "100%",
        height: 34,
        flexShrink: 0,
        whiteSpace: "nowrap",
        border: `1px solid ${style.border}`,
        borderRadius: 999,
        color: style.color,
        backgroundColor: style.background,
        fontSize: 14,
        fontWeight: 800,
        "& .MuiChip-label": { px: 1.75, whiteSpace: "nowrap" },
      }}
    />
  );
}
