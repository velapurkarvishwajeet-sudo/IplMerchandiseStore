# Backend design and operational assumptions

## System architecture

The API is the composition root. Application use cases depend on persistence abstractions; Infrastructure implements those abstractions with Cosmos DB and Identity SQL Server adapters.

```mermaid
flowchart LR
    Client["React storefront / API clients"] -->|"HTTPS · JSON · JWT"| Api["ASP.NET Core API"]
    Api --> Application["Application use cases<br/>commands, queries, validation"]
    Api --> Infrastructure["Infrastructure adapters<br/>DI composition, persistence"]
    Application --> Domain["Domain model<br/>entities, invariants, lifecycle"]
    Application --> Ports["Application persistence ports"]
    Infrastructure -.->|"implements"| Ports
    Infrastructure --> Cosmos[("Azure Cosmos DB for NoSQL")]
    Infrastructure --> Sql[("SQL Server<br/>ASP.NET Core Identity")]
```

The Domain project has no project dependencies. Application references Domain, Infrastructure references Application and Domain, and API references Application and Infrastructure. Controllers translate HTTP requests and authenticated claims into application calls; business rules and persistence work remain outside the controllers.

## Checkout workflow

Cart additions do not reserve stock. Checkout revalidates the cart against current catalogue and inventory data, then uses durable reservations to coordinate the cross-franchise order. This is a recoverable workflow rather than a distributed transaction.

```mermaid
sequenceDiagram
    actor Customer
    participant API as Orders API
    participant Handler as Checkout handler
    participant Lock as Customer cart lock
    participant Data as Customer, cart, catalogue, shipping
    participant Idem as Idempotency records
    participant Stock as Inventory reservations
    participant Orders as Orders container
    participant Worker as Checkout recovery worker

    Customer->>API: POST /api/v1/orders/checkout<br/>JWT + Idempotency-Key
    API->>Handler: customer claim + checkout request
    Handler->>Lock: acquire customer lock
    Handler->>Idem: lookup key and request fingerprint
    alt previously completed request
        Idem-->>Handler: completed order reference
        Handler->>Orders: load existing order
        Orders-->>Handler: existing order
        Handler-->>API: original order and totals
        API-->>Customer: return original order
    else new or retryable request
        Handler->>Data: load customer, cart, current products and shipping rate
        Handler->>Handler: validate ownership, availability, stock and accepted subtotal
        Handler->>Idem: persist Processing record
        loop each order line
            Handler->>Stock: conditionally reserve sellable quantity
        end
        Handler->>Orders: persist Confirmed order
        loop each reservation
            Handler->>Stock: commit reservation<br/>decrease on-hand and reserved quantities
        end
        Handler->>Data: clear and save cart
        Handler->>Idem: mark checkout Completed
        Handler-->>API: order and totals
        API-->>Customer: return order and totals
    end
    opt durable checkout is incomplete
        Worker->>Idem: load incomplete checkout records
        Worker->>Stock: commit or release active reservations
    end
    Note over Handler,Stock: A reservation failure releases earlier reservations.
```

The workflow holds the customer cart lock across checkout and persists an idempotency record so a repeated request can return the original order. Reservation writes use conditional Cosmos updates; competing checkouts cannot both consume the same sellable units. If a failure leaves durable state incomplete, the hosted reconciliation worker retries the appropriate commit or release action.

## API compatibility and contracts

The API exposes versioned `/api/v1` routes alongside the existing `/api` routes. Existing clients can continue calling their current paths. New catalogue clients should use `GET /api/v1/products`, which returns `{ "items": [], "continuationToken": null }`; the legacy products path retains its array body and also returns `X-Next-Continuation-Token` when another page exists. Product-list page sizes are bounded to 1–100, defaulting to 20. Pass the returned opaque Cosmos continuation token back unchanged. Do not construct cursors or change filters between pages. Search is case-insensitive partial product-name matching; product type and franchise filters can be combined.

Admin Console tables use server-side cursor paging with page sizes of 10 by default and a hard maximum of 50; the UI offers 10, 25, and 50 rows. Admin products use `GET /api/v1/products/admin`; dedicated page routes are `GET /api/v1/Franchises/admin/page`, `/api/v1/inventory/admin/page`, and `/api/v1/shipping-rates/admin/page`. The existing franchise, inventory, and public shipping-rate array routes remain unchanged for compatibility. Admin filters are applied before paging, and clients must restart from the first page when a filter or page size changes. Continuation tokens are opaque and must be reused with the same query filters.

The versioned API uses RFC Problem Details for validation and expected business failures: 400 for invalid input, 404 for missing resources, 409 for business conflicts, and 412 for stale conditional writes. Empty authorization and missing-resource responses are also represented as Problem Details. The checked-in `docs/openapi-v1.yaml` covers every versioned controller route, including JWT bearer security and public operations; it is copied to the API output and served as `/openapi/v1.yaml` in Development. Use this canonical YAML for client generation. The framework-generated `/openapi/v1.json` remains available as a supplementary runtime view and adds JWT security metadata, but it does not encode every application-specific conditional rule. Additive response fields, including stock availability and lowercase `etag`, do not remove legacy fields. Legacy product and order list responses remain arrays.
Checkout and cart mutation request IDs are supplied in the `Idempotency-Key` header on v1; older legacy checkout clients may continue sending the body key. If both checkout keys are present they must match. Order IDs and user-friendly order numbers are server-created. New order numbers use the `IPL-YYYYMMDD-` prefix plus 10 uppercase alphanumeric characters; existing orders retain their original numbers. Customer ownership derives from authenticated identity claims, never a caller-provided customer ID. Versioned order history uses continuation-token paging with newest-first `CreatedAtUtc`/ID ordering and optional inclusive UTC date bounds; legacy order listing remains an unpaged array for compatibility.

The Admin order listing supports case-insensitive partial customer-name or customer-ID filtering and stable placed-date sorting (`sortDirection=asc|desc`, default `desc`). Its page size defaults to 10 and is capped at 50. Customer filter, status, search, sort direction and page size must remain unchanged while following a continuation token.

## Persistence and concurrency

Cosmos documents use franchise partition keys for products, inventory, and related franchise catalogue records so common franchise-scoped reads and updates are single-partition operations. Carts, orders, and customer operations are partitioned by customer identity where configured. Cross-franchise checkout spans multiple franchise partitions and cannot be made atomic with a single Cosmos transactional batch; it relies on durable per-line reservations, ETags, compensation, and recovery. No second read database or service boundary is introduced.

Inventory adjustments are Admin-only; the API derives the audit actor from the authenticated NameIdentifier/sub claim and never trusts a caller-supplied actor. Adjustments require the current inventory ETag via `If-Match`; JSON exposes the opaque value as lowercase `etag`, while HTTP entity-tags are quoted. The response includes the next ETag, Cosmos conditional writes reject a concurrent stale update, and the API returns 412. Inventory adjustment only updates existing inventory records; bootstrap seeding creates starter inventory records. Reservation writes use ETags and same-franchise transactional batches to prevent stale overwrites and overselling.
Versioned cart reads and mutations expose lowercase `etag` in JSON and an HTTP `ETag` header. Existing-cart add, update, remove and clear operations require `If-Match`; a first add to a missing cart requires `If-None-Match: *`. Cart mutations also require an idempotency key. Exact retries replay the success message and current ETag; reusing a key with a different payload returns 409. A variant can appear only once in the cart; adding it again returns 409, and quantity changes use the update operation. A variant with a non-null edition size is limited to quantity one per cart, enforced when adding, updating, and checking out. Legacy cart routes remain available without these new cart ETag preconditions.
Product price changes require the product ETag through `If-Match`; price audit records are immutable. Cart mutation IDs and request fingerprints are stored in the separate idempotency records container, not in the cart document, so exact retries are no-ops without unbounded cart growth and mismatched key reuse conflicts. Cosmos TTL expires completed/failed records after their retention period; processing checkout records are retained for recovery. SKU uniqueness is scoped to franchise and enforced with deterministic SKU-registration documents created atomically with new products in the same franchise partition. Existing legacy products require a one-time registration backfill; until then the application pre-check does not prevent concurrent creation races for those legacy SKUs. Cosmos composite indexes for product name/ID and order timestamp/ID support stable paged ordering and are ensured by the initializer.

## Checkout and pricing assumptions

The cart's prices and availability are display snapshots only. Checkout re-reads current product, variant, stock, and destination shipping rate data; client-submitted prices are never trusted. Checkout does not silently accept price changes: clients must display the current cart snapshot and require the customer to confirm the refreshed total before sending a checkout request. The server persists order-line prices from current catalogue values.

Payment remains Cash on Delivery only. COD payment status stays pending until an explicitly authorized collection workflow records payment. Money is decimal INR with at most two fractional digits. There is no tax, distance pricing, payment gateway, or courier integration.

## Known limitations and decisions

- Public product listing remains 20 by default with a maximum of 100. Admin product, franchise, inventory, shipping-rate, and order tables use 10 by default and a maximum of 50. Product, franchise, inventory and order pages use Cosmos continuation tokens; the small finite shipping-rate list uses an opaque offset cursor. Tokens are tied to the same query and must be treated as opaque.
- Franchise-scoped SKU uniqueness is enforced by deterministic SKU-registration documents created atomically with the product in the same Cosmos franchise partition. Existing legacy products without registration documents are protected by the application pre-check; a one-time registration backfill is required before relying on race-free uniqueness for those legacy SKUs.
- Price update and immutable price audit writes span separate Cosmos containers and are not transactionally atomic; an audit-write outage after the product replacement requires operational reconciliation.
- Cross-franchise operations are sagas, not distributed transactions. A hosted recovery worker reconciles incomplete checkout records every 30 seconds; active processing records younger than two minutes are excluded to avoid racing a live request. Cosmos TTL alone is not a reservation-release mechanism.
- The confirmed order-number policy is server-generated order ID plus user-friendly order number; the client-supplied idempotency key is not an order identifier.
- Order lifecycle follows the existing Domain transitions. Cancellation is only supported before shipment/delivery; COD payment collection is separate from fulfilment status.
- The assessment product types are Jersey, Cap, Flag, Signed Photograph, and Other. Existing product-type storage remains string-based, so strict enumeration validation/migration is still required before treating that list as enforced.
- Cart retrieval returns the saved price/stock snapshots plus current price, sellable stock, availability, and change indicators. Clients must display and obtain acceptance of changed prices; checkout independently revalidates current product, variant, price, and stock.
- Reservation audit writes also occur after the same-partition reservation batch. Operational reconciliation is required if those audit writes fail.
- A two-minute recovery grace period avoids reconciling normal in-flight checkouts, but very long-running checkout requests may still overlap recovery; production deployments should add an explicit lease/heartbeat before increasing request duration.
- Indian state/UT shipping rates remain flat-rate records. Current seeded values are bootstrap data, not a shipping-provider integration.

## Cosmos containers and partition boundaries

| Container | Partition key | Primary responsibility |
|---|---|---|
| `Franchises` | `/id` | Franchise catalogue records |
| `Products` | `/franchiseId` | Franchise products and SKU registrations |
| `Inventory` | `/franchiseId` | On-hand and reserved quantities |
| `InventoryAudits` | `/franchiseId` | Stock adjustment and reservation audit records |
| `PriceAudits` | `/franchiseId` | Immutable product price history |
| `Customers` | `/id` | Customer profile and delivery addresses |
| `Carts` | `/customerId` | Customer cart and mutation metadata |
| `CartMutationLocks` | `/customerId` | Expiring cart/checkout mutation locks |
| `Orders` | `/customerId` | Customer orders and status history |
| `ShippingRates` | `/stateCode` | Active flat-rate shipping by destination |
| `IdempotencyRecords` | `/customerId` | Durable request deduplication and recovery state |

ASP.NET Core Identity users, roles and credentials are stored in SQL Server through EF Core. Cosmos partitioning keeps common customer or franchise operations within a partition; checkout across franchises still requires the compensating workflow shown above.
