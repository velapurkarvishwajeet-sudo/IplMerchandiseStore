import { useCallback, useEffect, useRef, useState } from "react";
import type { AdminListing } from "./adminApi";

type PageFetcher<T> = (
  pageSize: number,
  continuationToken: string | null,
) => Promise<AdminListing<T>>;

export default function useAdminCursorTable<T>(
  fetchPage: PageFetcher<T>,
  setError: (message: string) => void,
) {
  const [items, setItems] = useState<T[]>([]);
  const [pageSize, setPageSize] = useState(10);
  const [page, setPage] = useState(0);
  const [continuationToken, setContinuationToken] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const tokens = useRef<Array<string | null>>([null]);
  const requestId = useRef(0);

  const loadPage = useCallback(async (pageIndex: number) => {
    const request = ++requestId.current;
    setIsLoading(true);
    setError("");
    if (pageIndex === 0) setItems([]);

    try {
      const result = await fetchPage(pageSize, tokens.current[pageIndex] ?? null);
      if (request !== requestId.current) return;

      tokens.current = tokens.current.slice(0, pageIndex + 1);
      if (result.continuationToken)
        tokens.current[pageIndex + 1] = result.continuationToken;
      setItems(result.items);
      setPage(pageIndex);
      setContinuationToken(result.continuationToken);
    } catch (loadError: unknown) {
      if (request === requestId.current)
        setError(loadError instanceof Error ? loadError.message : "Unable to load table data.");
    } finally {
      if (request === requestId.current) setIsLoading(false);
    }
  }, [fetchPage, pageSize, setError]);

  useEffect(() => {
    tokens.current = [null];
    const timer = window.setTimeout(() => void loadPage(0), 0);
    return () => window.clearTimeout(timer);
  }, [loadPage]);

  const changePage = useCallback((nextPage: number) => {
    if (nextPage < 0 || nextPage > page + 1 || (nextPage === page + 1 && !continuationToken))
      return;
    void loadPage(nextPage);
  }, [continuationToken, loadPage, page]);

  const changePageSize = useCallback((nextPageSize: number) => {
    if (![10, 25, 50].includes(nextPageSize)) return;
    tokens.current = [null];
    setPage(0);
    setContinuationToken(null);
    setPageSize(nextPageSize);
  }, []);

  const refresh = useCallback(() => {
    tokens.current = [null];
    setPage(0);
    setContinuationToken(null);
    return loadPage(0);
  }, [loadPage]);

  return {
    items,
    page,
    pageSize,
    hasNextPage: Boolean(continuationToken),
    isLoading,
    changePage,
    changePageSize,
    refresh,
  };
}
