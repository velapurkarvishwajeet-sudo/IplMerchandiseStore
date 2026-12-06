# Postman collection

Import `IPL-Merchandise-Store.postman_collection.json` into Postman. The default base URL uses the HTTP Development profile (`http://localhost:5233`); change `baseUrl` if the API runs elsewhere. Start the API with its configured SQL Server Identity database and Cosmos DB available before exercising these requests.

## Authentication and Admin provisioning

The API startup seeds the `Customer` and `Admin` **roles**. It also creates or assigns a bootstrap Admin account when both `AdminBootstrap:Email` and `AdminBootstrap:Password` are provided through a secret configuration provider. No credentials are committed to the repository, and public registration (`POST /api/auth/register`) always grants only `Customer`.

For local development, the recommended path is to run `.\scripts\setup-secrets.ps1` from the repository root before starting the API. It displays sample formats for the Cosmos DB and SQL Server connection strings, accepts the Admin email/password, and stores them in User Secrets. Alternatively, set secrets against the API project manually (substitute a unique Admin email and a strong password that meets the Identity policy: at least 8 characters, uppercase, lowercase, digit, and non-alphanumeric character):

```powershell
dotnet user-secrets set "AdminBootstrap:Email" "admin@your-development-domain.example" --project src/IplMerchandise.Api
dotnet user-secrets set "AdminBootstrap:Password" "<your-unique-strong-password>" --project src/IplMerchandise.Api
```

Restart the API with its configured SQL Server Identity database. The startup bootstrapper creates the account if it does not exist, or assigns the Admin role to the configured existing email; it does not reset an existing account's password. The `Admin` role is created first. If only one setting is present, or Identity rejects account creation/role assignment, startup fails explicitly instead of pretending provisioning succeeded. In deployed environments, supply these settings from the approved secret store/environment and remove the bootstrap password after the account has been provisioned; the existing Admin assignment remains in Identity.

Set the collection's `adminEmail` and `adminPassword` variables to those same values, then run **Authentication → Login admin**. A successful response saves the JWT as `adminToken`. Provision a separate normal customer using **Register customer** (once) or login with an existing customer using **Login customer**; the two tokens are stored independently. Never store these credentials in the collection, source control, or shared Postman environments.

## Suggested request order

1. Run **Register customer** once, then **Login customer** on later runs. Its script saves `customerToken` and `customerId`.
2. Run public franchise and product lookups. The scripts save a `franchiseId`, `productId`, and `variantId` from the first returned records.
3. Add a customer address; its script saves `addressId`. Add a cart item before checkout. Each variant can appear only once in a cart; use the update request to change its quantity. Limited-edition variants (with a non-null edition size) allow only one unit per cart, including at checkout. Add, update, and remove cart requests include unique `Idempotency-Key` values; use a new key for each intentional mutation.
4. Run checkout to create a COD order and save `orderId`, then list/get/cancel or use Admin fulfilment requests as appropriate. Checkout requires a shipping rate for the address state.
5. Login as the provisioned Admin, then run the requests in **Admin-only operations**.
6. Run **Authorization checks → Customer token must be denied franchise creation** with a valid customer token. The expected result is HTTP 403. The matching Admin request should be permitted subject to valid request data.

The fixture collection uses real state-code and request shapes. The franchise/product creation, stock adjustment, shipping-rate deactivation, order cancellation, and fulfilment requests change data; use a development database. The Maharashtra deactivation request can affect checkout, so run it last or reactivate the rate afterward. Change the sample franchise code, SKU, or other unique values before repeating create requests against the same database. Some lookups return 404 until a customer profile, cart, address, or order has been created.

## Controller endpoint coverage

The collection exercises the legacy-compatible `/api` routes. New clients can use `/api/v1`; the versioned checkout contract additionally requires `acceptedSubtotal` from the latest cart response, and versioned product/order listings return cursor-page objects.

The collection includes requests for every controller:

- `AuthController`: register and login.
- `FranchisesController`: public list and Admin create.
- `ProductsController`: public list and Admin create.
- `InventoryController`: list and Admin stock adjustment.
- `ShippingRatesController`: list, get by state, Admin create/reactivate, update, and deactivate.
- `CustomersController`: get/update profile; add, update, set-default, and remove addresses.
- `CartsController`: get, add, update, remove, and clear cart.
- `OrdersController`: checkout, list, get order/history, and cancel.
- `OrderFulfilmentController`: Admin status update and checkout reconciliation.

Collection variables contain placeholders only. JWTs are stored in Postman collection variables at runtime; avoid exporting or sharing a collection after login if it contains live tokens.
