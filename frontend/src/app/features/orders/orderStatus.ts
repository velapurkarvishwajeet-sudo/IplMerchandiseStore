const statuses = [
  { label: "Pending", color: "#8A4B08", background: "#FFF7E6", border: "#F2D38C" },
  { label: "Confirmed", color: "#175CD3", background: "#EFF8FF", border: "#B2DDFF" },
  { label: "Processing", color: "#6941C6", background: "#F4F3FF", border: "#D9D6FE" },
  { label: "Packed", color: "#6941C6", background: "#F4F3FF", border: "#D9D6FE" },
  { label: "Shipped", color: "#175CD3", background: "#EFF8FF", border: "#B2DDFF" },
  { label: "Delivered", color: "#067647", background: "#ECFDF3", border: "#ABEFC6" },
  { label: "Cancelled", color: "#B42318", background: "#FEF3F2", border: "#FECDCA" },
] as const;

const unknownStatus = {
  label: "Unknown",
  color: "#475467",
  background: "#F2F4F7",
  border: "#D0D5DD",
};

export function getOrderStatusStyle(status: number) {
  return statuses[status] ?? unknownStatus;
}
