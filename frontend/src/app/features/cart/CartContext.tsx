/* eslint-disable react-refresh/only-export-components */
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
} from "react";
import type { PropsWithChildren } from "react";

import type { ShopProduct } from "../shop/shopData";
import { useCatalogue } from "../shop/useCatalogue";
import { useAuth } from "../auth/AuthContext";

import {
  addCartItem,
  clearCustomerCart,
  deleteCartItem,
  getCustomerCart,
  updateCartItem,
} from "./cartApi";
import type { ApiCart, ApiCartItem } from "./cartApi";

export interface CartItem {
  cartItemId: string;
  product: ShopProduct | null;
  variantId: string;
  size: string;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
}

interface CartContextValue {
  items: CartItem[];
  itemCount: number;
  subtotal: number;
  currentSubtotal: number;
  hasPriceChanges: boolean;
  isLoading: boolean;
  error: string;
  addItem: (
    product: ShopProduct,
    variantId: string,
    quantity?: number,
  ) => Promise<void>;
  updateQuantity: (
    variantId: string,
    quantity: number,
  ) => Promise<void>;
  removeItem: (variantId: string) => Promise<void>;
  refreshCart: () => Promise<void>;
  clearCart: () => Promise<void>;
}

const CartContext = createContext<CartContextValue | undefined>(undefined);

function mapCartItems(
  cart: ApiCart,
  products: ShopProduct[],
): CartItem[] {
  return cart.items.map((item: ApiCartItem) => {
    const product =
      products.find((candidate) => candidate.id === item.productId) ?? null;

    const variant = product?.variants.find(
      (candidate) => candidate.id === item.variantId,
    );

    return {
      cartItemId: item.id,
      product,
      variantId: item.variantId,
      size: variant?.size ?? "Unavailable",
      quantity: item.quantity,
      unitPrice: item.unitPriceAtAdd,
      totalPrice: item.totalPrice,
    };
  });
}

export function CartProvider({ children }: PropsWithChildren) {
  const { isAuthenticated } = useAuth();
  const { data: catalogue } = useCatalogue();

  const [cart, setCart] = useState<ApiCart | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState("");
  const cartRef = useRef<ApiCart | null>(null);
  const refreshSequence = useRef(0);
  const mutationQueue = useRef<Promise<void>>(Promise.resolve());

  const setCurrentCart = useCallback((nextCart: ApiCart | null) => {
    cartRef.current = nextCart;
    setCart(nextCart);
  }, []);

  const enqueueMutation = useCallback(
    <T,>(operation: () => Promise<T>): Promise<T> => {
      const result = mutationQueue.current.then(operation);
      mutationQueue.current = result.then(
        () => undefined,
        () => undefined,
      );
      return result;
    },
    [],
  );

  const products = useMemo(
    () => catalogue?.products ?? [],
    [catalogue?.products],
  );

  const refreshCart = useCallback(async () => {
    if (!isAuthenticated) {
      refreshSequence.current++;
      setCurrentCart(null);
      setError("");
      return;
    }

    const sequence = ++refreshSequence.current;
    setIsLoading(true);
    setError("");

    try {
      const response = await getCustomerCart();
      if (sequence === refreshSequence.current) {
        setCurrentCart(response);
      }
    } catch (err) {
      if (sequence === refreshSequence.current) {
        setError(
          err instanceof Error ? err.message : "Unable to load your cart.",
        );
      }
    } finally {
      if (sequence === refreshSequence.current) {
        setIsLoading(false);
      }
    }
  }, [isAuthenticated, setCurrentCart]);

  useEffect(() => {
    if (!isAuthenticated) {
      // Synchronous auth-state synchronization keeps cart state consistent after logout.
      refreshSequence.current++;
      cartRef.current = null;
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setCart(null);
      setError("");
      return;
    }

    void refreshCart();
  }, [isAuthenticated, refreshCart, setCurrentCart]);

  const addItem = useCallback(
    async (
      product: ShopProduct,
      variantId: string,
      quantity = 1,
    ) => {
      if (!isAuthenticated) {
        throw new Error("Please sign in before adding items to your cart.");
      }

      if (quantity < 1 || quantity > 10) {
        throw new Error("Quantity must be between 1 and 10.");
      }

      const variant = product.variants.find(
        (candidate) => candidate.id === variantId,
      );

      if (!variant) {
        throw new Error("Please select a valid product variant.");
      }

      await enqueueMutation(async () => {
        await addCartItem(
          {
            franchiseId: product.franchiseId,
            productId: product.id,
            variantId,
            quantity,
          },
          cartRef.current?.etag,
        );

        await refreshCart();
      });
    },
    [isAuthenticated, enqueueMutation, refreshCart],
  );

  const updateQuantity = useCallback(
    async (variantId: string, quantity: number) => {
      if (quantity <= 0) {
        await enqueueMutation(async () => {
          await deleteCartItem(variantId, cartRef.current?.etag);
          await refreshCart();
        });
      } else {
        if (quantity > 10) {
          throw new Error("Maximum quantity is 10.");
        }

        await enqueueMutation(async () => {
          const item = cartRef.current?.items.find(
            (candidate) => candidate.variantId === variantId,
          );
          if (!item) {
            throw new Error("Cart item could not be found.");
          }

          const product = products.find(
            (candidate) => candidate.id === item.productId,
          );
          if (!product) {
            throw new Error("Product details are unavailable.");
          }

          await updateCartItem(
            variantId,
            { quantity },
            cartRef.current?.etag,
          );
          await refreshCart();
        });
      }
    },
    [enqueueMutation, products, refreshCart],
  );

  const removeItem = useCallback(
    async (variantId: string) => {
      await enqueueMutation(async () => {
        await deleteCartItem(variantId, cartRef.current?.etag);
        await refreshCart();
      });
    },
    [enqueueMutation, refreshCart],
  );

  const clearCart = useCallback(async () => {
    await enqueueMutation(async () => {
      await clearCustomerCart(cartRef.current?.etag);
      await refreshCart();
    });
  }, [enqueueMutation, refreshCart]);

  const items = useMemo(
    () => (cart ? mapCartItems(cart, products) : []),
    [cart, products],
  );

  const currentSubtotal = useMemo(
    () =>
      cart?.items.reduce(
        (total, item) =>
          total +
          (item.currentUnitPrice ?? item.unitPriceAtAdd) *
            item.quantity,
        0,
      ) ?? 0,
    [cart],
  );

  const hasPriceChanges =
    cart?.items.some((item) => item.isPriceChanged) ?? false;

  const value = useMemo<CartContextValue>(
    () => ({
      items,
      itemCount: cart?.totalQuantity ?? 0,
      subtotal: cart?.totalAmount ?? 0,
      currentSubtotal,
      hasPriceChanges,
      isLoading,
      error,
      addItem,
      updateQuantity,
      removeItem,
      refreshCart,
      clearCart,
    }),
    [
      items,
      cart,
      currentSubtotal,
      hasPriceChanges,
      isLoading,
      error,
      addItem,
      updateQuantity,
      removeItem,
      refreshCart,
      clearCart,
    ],
  );

  return (
    <CartContext.Provider value={value}>
      {children}
    </CartContext.Provider>
  );
}

export function useCart(): CartContextValue {
  const context = useContext(CartContext);

  if (!context) {
    throw new Error("useCart must be used within a CartProvider.");
  }

  return context;
}