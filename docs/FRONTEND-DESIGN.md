# Frontend design

## Overview

The customer storefront and Admin Console are a single-page React application. Vite provides local development and production bundling; React Router owns route selection, Material UI provides the component system, and TanStack Query caches server reads.

## Runtime and provider structure

```mermaid
flowchart TD
    Browser["React root<br/>StrictMode"]
    Providers["AppProviders"]
    Theme["MUI ThemeProvider + CssBaseline"]
    Query["TanStack QueryClientProvider"]
    Auth["AuthProvider"]
    Cart["CartProvider"]
    Router["BrowserRouter"]
    Routes["AppRoutes"]
    Layout["StoreLayout<br/>header + outlet + footer"]
    Views["Storefront, account and admin pages"]

    Browser --> Providers
    Providers --> Theme
    Theme --> Query
    Query --> Auth
    Auth --> Cart
    Cart --> Router
    Router --> Routes
    Routes --> Layout
    Layout --> Views
```

`AppProviders` owns the shared theme, query client, authentication context and cart context. The router is mounted inside those providers. The query client defaults to a one-minute stale time, one retry and no focus refetch; catalogue data uses a five-minute stale time.

## Route map

| Route | Screen | Access behavior |
|---|---|---|
| `/` | Home | Admin users are redirected to `/admin` |
| `/shop` | Catalogue and filters | Public |
| `/products/:productId` | Product details | Public |
| `/cart` | Customer cart | Sign-in required for account cart operations |
| `/checkout` | Address, shipping, COD and order summary | Prompts for sign-in |
| `/orders` | Customer order history | Prompts for sign-in |
| `/orders/:orderId` | Order details and eligible cancellation | Customer order access |
| `/profile` | Customer profile and addresses | Customer account |
| `/admin` | Franchise, product, inventory, shipping and order management | `RoleRoute` requires the Admin role |
| `/login`, `/register` | Authentication | Public |

`StoreLayout` provides the shared header and footer. The frontend role check improves navigation and access experience; the API independently enforces authentication, authorization and customer ownership.

## Client-to-API and state flow

```mermaid
flowchart LR
    Page["Route component"] --> Feature["Feature API module<br/>catalogue, cart, orders, customer"]
    Feature --> Client["apiClient<br/>JSON, bearer token, errors"]
    Client -->|"HTTPS /api/v1"| Backend["ASP.NET Core API"]
    Backend --> Response["Typed response / Problem Details"]
    Response --> Client
    Client --> Feature
    Feature --> Page
    Query["TanStack Query<br/>catalogue and server reads"] -.-> Page
    Auth["AuthContext<br/>session and role"] -.-> Page
    Cart["CartContext<br/>cart, totals and mutations"] -.-> Page
```

- Feature API modules keep endpoint paths and request/response types close to the feature that uses them.
- `apiClient` adds the stored bearer token, parses JSON and Problem Details, and maps common API failures to customer-facing messages. `VITE_API_BASE_URL` can override the default `https://localhost:7163`.
- `AuthContext` persists the access token and user summary in browser `localStorage`, clears expired or malformed sessions, and exposes authentication and role state. Do not put credentials or server secrets in Vite environment variables; client-side variables are bundled into the browser application.
- TanStack Query is used for shared server reads such as catalogue and customer profile data. The cart has a dedicated context because it coordinates totals and multiple customer mutations.
- `CartContext` serializes mutations in the browser, refreshes the server cart after successful mutations, and exposes snapshot and current-price totals. `cartApi` sends idempotency keys and ETag preconditions; after one stale-cart 412 it reloads the ETag and retries the same mutation key once. A variant can be added only once; limited-edition variants (non-null edition size) are restricted to one unit per cart, and cart action errors are shown in a popup.

## Checkout and order experience

```mermaid
sequenceDiagram
    actor Customer
    participant Checkout as CheckoutPage
    participant Cart as CartContext
    participant API as Feature API / API client
    participant Backend as Orders API
    participant Orders as Order details route

    Checkout->>Cart: read cart, price changes and totals
    Checkout->>API: load addresses and active shipping rates
    Customer->>Checkout: choose address / accept changed subtotal
    Checkout->>API: checkout + Idempotency-Key
    API->>Backend: POST /api/v1/orders/checkout + bearer token
    Backend-->>API: confirmed order
    API-->>Checkout: order details
    Checkout->>Cart: refresh persisted cart
    Checkout->>Orders: navigate to created order
```

The browser displays shipping from the active rate for the selected address, while the backend independently recalculates and validates prices, inventory and shipping. A successful checkout refreshes the shared cart before navigation so the header count and cart page do not retain stale client state. The order detail view renders the stored shipping charge, totals and status; cancellation is offered only for statuses accepted by the API.

## UI and responsive conventions

- The MUI theme centralizes the primary franchise-store red, dark text, light page background, typography and base button/card shapes.
- Feature pages use responsive MUI layout primitives and local `sx` styles for page-specific treatment; `index.css` contains global resets, typography and storefront shell styles.
- Order status colors are shared between the order list and details view. Status text remains separate from the order number to preserve readability.
- Loading, empty and API-error states are rendered by the owning route or feature; the API client supplies consistent human-readable error messages.
- Header navigation adapts to a mobile menu; product grids and checkout/order layouts collapse to single-column layouts on narrow viewports.

## Local frontend workflow

From `frontend/`:

```powershell
npm ci
npm run dev
```

The development server uses Vite. To point it at a different API origin, set `VITE_API_BASE_URL` in a local `.env.local` file; do not commit local environment files or secrets.

```powershell
npm test
npm run lint
npm run build
```

Tests use Vitest and Testing Library. The production build runs TypeScript project checks before bundling.
