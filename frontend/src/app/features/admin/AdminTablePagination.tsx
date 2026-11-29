import { Button, MenuItem, Stack, TextField, Typography } from "@mui/material";

interface AdminTablePaginationProps {
  page: number;
  pageSize: number;
  itemCount: number;
  hasNextPage: boolean;
  isLoading?: boolean;
  onPageChange: (page: number) => void;
  onPageSizeChange: (pageSize: number) => void;
}

export default function AdminTablePagination({
  page,
  pageSize,
  itemCount,
  hasNextPage,
  isLoading = false,
  onPageChange,
  onPageSizeChange,
}: AdminTablePaginationProps) {
  const firstItem = itemCount === 0 ? 0 : page * pageSize + 1;
  const lastItem = page * pageSize + itemCount;

  return (
    <Stack
      direction="row"
      spacing={1}
      alignItems="center"
      justifyContent="flex-end"
      sx={{ mt: 1.5 }}
    >
      <Typography variant="body2" color="text.secondary">
        Rows per page
      </Typography>
      <TextField
        select
        size="small"
        value={pageSize}
        onChange={(event) => onPageSizeChange(Number(event.target.value))}
        inputProps={{ "aria-label": "Rows per page" }}
        sx={{ width: 82 }}
      >
        {[10, 25, 50].map((size) => (
          <MenuItem key={size} value={size}>{size}</MenuItem>
        ))}
      </TextField>
      <Typography variant="body2" color="text.secondary" sx={{ minWidth: 68, textAlign: "center" }}>
        {firstItem}–{lastItem}
      </Typography>
      <Button
        size="small"
        aria-label="Previous page"
        disabled={page === 0 || isLoading}
        onClick={() => onPageChange(page - 1)}
      >
        Previous
      </Button>
      <Button
        size="small"
        aria-label="Next page"
        disabled={!hasNextPage || isLoading}
        onClick={() => onPageChange(page + 1)}
      >
        Next
      </Button>
    </Stack>
  );
}
