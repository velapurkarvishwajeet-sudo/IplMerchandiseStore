# IPL Merchandise Store frontend

The frontend is the customer storefront and Admin Console for the IPL Merchandise Store. It is a React and TypeScript single-page application built with Vite and Material UI.

## Architecture

- `src/app/AppRoutes.tsx` defines storefront, customer account, order and Admin Console routes.
- `src/app/providers/AppProviders.tsx` configures the MUI theme, TanStack Query, authentication and cart providers.
- `src/app/features/` contains feature pages and their API modules for authentication, catalogue, cart, customer profiles, orders and admin management.
- `src/app/services/api/apiClient.ts` handles JSON requests, bearer-token attachment and API error presentation.
- `src/app/components/` contains shared layout, routing and presentation components.

See the [frontend design document](../docs/FRONTEND-DESIGN.md) for route/state diagrams, checkout flow and UI conventions. See the [backend design document](../docs/BACKEND-DESIGN.md) for API, persistence and checkout behavior.

## Local development

Install dependencies and start Vite:

```powershell
npm ci
npm run dev
```

The API base URL defaults to `https://localhost:7163`. Set `VITE_API_BASE_URL` in an untracked `.env.local` file to use another API origin. Vite environment variables are public to the browser bundle; never put credentials or server secrets in them.

## Validation

```powershell
npm test
npm run lint
npm run build
```

Tests use Vitest and Testing Library. `npm run build` runs TypeScript checks and then creates the production Vite bundle.
