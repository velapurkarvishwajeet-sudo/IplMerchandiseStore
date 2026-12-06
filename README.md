
# IPL Merchandise Store

A multi-franchise IPL merchandise e-commerce application.

## Technology Stack

### Backend
- .NET 10
- ASP.NET Core Web API
- Clean Architecture
- CQRS
- Azure Cosmos DB for NoSQL

### Identity
- ASP.NET Core Identity
- Entity Framework Core
- SQL Server
- JWT Bearer Authentication

### Frontend
- React and TypeScript
- Vite, Material UI and React Router
- TanStack Query

### Testing
- xUnit application and integration tests
- Vitest and Testing Library frontend tests

### Local Development
- Cosmos DB Emulator
- SQL Server
- Docker

## Solution Structure

- `IplMerchandise.Domain` - Domain entities and business rules
- `IplMerchandise.Application` - Application use cases
- `IplMerchandise.Infrastructure` - Database and external integrations
- `IplMerchandise.Api` - HTTP API
- `tests` - Automated tests
- `frontend` - React application

## Design documentation

- [Backend design](docs/BACKEND-DESIGN.md) — API boundaries, persistence, partitioning, checkout/reservation flow, concurrency and operational assumptions.
- [Frontend design](docs/FRONTEND-DESIGN.md) — route map, provider/state ownership, API client flow, checkout UI and responsive conventions.
- [Versioned API contract](docs/openapi-v1.yaml) — canonical OpenAPI document for `/api/v1`.

The design documents include Mermaid architecture and sequence diagrams. Markdown hosts that support Mermaid (including GitHub) render these as diagrams.

## Getting Started

### Prerequisite: configure local secrets

Before starting the API or running Cosmos-backed integration tests, make sure the required local services are available (SQL Server for Identity and Cosmos DB/Emulator for application data). From the repository root, run the setup script once:

```powershell
.\scripts\setup-secrets.ps1
```

If PowerShell says script execution is disabled, launch it with a process-scoped bypass (this does not change the machine or user execution policy):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\setup-secrets.ps1
```

The script displays sample formats before asking for secrets. For the API Cosmos Emulator, use a full connection string such as `AccountEndpoint=https://localhost:8081/;AccountKey=<emulator-key>;DisableServerCertificateValidation=True;`; the integration-test Cosmos connection is prompted separately. SQL examples are `Server=localhost;Database=IplMerchandiseIdentity;Trusted_Connection=True;TrustServerCertificate=True` or, for SQL authentication, `Server=localhost;Database=IplMerchandiseIdentity;User Id=<user>;Password=<password>;TrustServerCertificate=True`. Replace placeholders with your actual local service values and paste complete connection strings without surrounding quotes. The script prompts for a JWT signing key, Admin email, and Admin password. The JWT key must be at least 32 UTF-8 bytes; the short sample key previously provided does not meet the API's validation requirement. The Admin password must satisfy the Identity password policy.

The API User Secrets document is replaced with exactly this valid JSON shape (the script fills in your input values):

```json
{
  "Jwt:SecretKey": "<your-32-byte-or-longer-key>",
  "ConnectionStrings:IdentityDb": "<your-SQL-Server-connection-string>",
  "ConnectionStrings:CosmosDb": "<your-API-Cosmos-connection-string>",
  "AdminBootstrap": {
    "Email": "<your-admin-email>",
    "Password": "<your-admin-password>"
  }
}
```

The integration-test User Secrets document contains only:

```json
{
  "ConnectionStrings:CosmosDb": "<your-test-Cosmos-connection-string>"
}
```

These are valid JSON examples with placeholders; do not copy the placeholder values. Existing values in both project stores are cleared/replaced on each run; no other properties are written, and prior values are not merged. Issuer, audience, token expiry, and the Cosmos database name use the non-secret defaults in `appsettings.json`. Secret prompts are hidden, and no secret values are written into tracked files.
.NET User Secrets are local-development storage and are not encrypted, so protect the Windows user account and use an approved secret manager for shared or production deployments. Integration repository tests target the `IplMerchandiseStore` database and can create/delete test documents; use an isolated test Cosmos account/database and do not point them at production data.

### Provision Azure Cosmos DB

The manual GitHub Actions workflow at `.github/workflows/provision-cosmos.yml` deploys the project-specific account, database, containers, indexes, and cart-lock TTL from `infra/main.bicep`. It uses serverless throughput because the application creates containers without configuring RU/s, enables continuous 7-day backup, disables account-key authentication, and creates a user-assigned managed identity with Cosmos DB Built-in Data Contributor access so application startup can ensure the schema exists.

Before running it, configure the GitHub repository secrets `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, and `AZURE_SUBSCRIPTION_ID` for an Azure app registration/service principal with a GitHub Actions federated credential. Grant that deployment identity permission to create resources and role assignments in the target subscription/resource group (for example, Contributor plus Role Based Access Control Administrator at the resource-group scope). Then run **Actions → Provision Cosmos DB → Run workflow**, providing a resource group, Azure region, and globally unique lowercase Cosmos account name.

The workflow outputs the Cosmos endpoint and the user-assigned identity's client ID. Attach that identity to the API's Azure host and configure `CosmosDb__AccountEndpoint`, `CosmosDb__ManagedIdentityClientId`, `CosmosDb__DatabaseName=IplMerchandiseStore`, and `Startup__InitializeCosmosSchema=false` (the template provisions the schema). The identity is granted data access only to that database. The API uses `DefaultAzureCredential` for Entra ID when an account endpoint is configured; local development can continue using `ConnectionStrings__CosmosDb` with the Cosmos DB Emulator. The API still requires its separate SQL Server `ConnectionStrings__IdentityDb` and JWT/bootstrap settings. Public network access is enabled so a host without private networking can connect; restrict it with private endpoints or appropriate network rules before production deployment.

Save the Admin password in a password manager before entering it. Start the API once after setup so startup creates or assigns the Admin account in Identity. After successful startup, remove the bootstrap password from the API secrets store (the Admin account and role assignment remain):

```powershell
dotnet user-secrets remove "AdminBootstrap:Password" --project src/IplMerchandise.Api
```

Enter the configured Admin email/password into Postman only when needed to log in. Never commit or share the generated User Secrets files or live Postman tokens.

### Backend API contracts

The API supports both legacy `/api/...` routes and versioned `/api/v1/...` routes. Existing clients can keep the legacy routes and response shapes; legacy checkout may continue sending its idempotency key in the body, while v1 requires the `Idempotency-Key` header (if both are sent, they must match). Use `/api/v1/products` for continuation-token catalogue paging and `/api/v1/orders` for newest-first customer order paging (`pageSize` 1–100, optional UTC `fromUtc`/`toUtc`). Keep continuation tokens opaque and reuse the same filters between pages. Checkout accepts `acceptedSubtotal` only when the customer confirms the current server-calculated subtotal; it is required when the current subtotal differs from saved cart snapshots, and any supplied value must match the server total. A cart can contain only one line per variant: adding an existing variant returns 409, while changing its quantity uses the update operation. Variants with an edition size are limited to quantity one per cart; add, update, and checkout validate this rule. Cart reads return a cart ETag; v1 cart mutations require idempotency keys and current ETag preconditions (use `If-None-Match: *` only for the first add to a cart that does not yet exist). The API derives customer ownership from authenticated claims. Use the checked-in [OpenAPI v1 contract](docs/openapi-v1.yaml), also served as `/openapi/v1.yaml` in Development, as the authoritative contract for client generation. The framework-generated `/openapi/v1.json` is supplementary; it includes JWT security metadata but may not express all state-dependent business rules.

Admin Console tables use server-side pagination with a default page size of 10 and a maximum of 50 (the UI offers 10, 25, and 50). Product and order listings use their paged admin endpoints; franchises, inventory and shipping rates have dedicated admin page routes so the existing array responses used by other clients remain compatible. Keep the same filters and page size while following continuation tokens.

Startup database work is configurable through the `Startup` settings. By default, the API seeds Identity roles/bootstrap administrator, ensures Cosmos DB containers and indexes exist, and seeds the starter catalogue. After the first successful setup, set `Startup:SeedIdentity=false` and `Startup:SeedStarterCatalog=false` to skip recurring seed checks. Set `Startup:InitializeCosmosSchema=false` only when the target Cosmos database and all required containers/indexes already exist; otherwise startup will skip creating them. These settings can be overridden with environment variables such as `Startup__SeedStarterCatalog=false` or local User Secrets.

Readiness checks are available at `/health/ready` (Cosmos DB and Identity SQL Server); `/health/live` is a liveness-only probe. An automated hosted worker periodically reconciles durable incomplete checkout workflows. See [Backend design and operational assumptions](docs/BACKEND-DESIGN.md) for partitioning, concurrency and known limitations.

### API logging and correlation

The API writes structured JSON logs to stdout in UTC. Every request (GET, POST, PUT, PATCH, DELETE, health checks, and other routes) receives a fresh `X-Correlation-ID` response header; it is also included in the JSON logging scope and in generic 500 Problem Details responses. W3C `TraceId`/`SpanId` fields are added when ASP.NET Core has an active distributed-tracing activity. Use the correlation ID to find that single request, and the trace ID to connect related operations across services.

Completion logs include the HTTP method, route template (not concrete path values), status code, and duration; routine 4xx responses are informational, while auth/throttle failures and server errors are elevated. Authentication, checkout, cart/customer changes, catalogue and inventory administration, shipping-rate changes, and order fulfilment emit focused operation events without entity identifiers or submitted values; dependency readiness, schema initialization, and recovery work add small structured events with counts/categories only. Unhandled failures log the exception type and stack trace (Cosmos failures also include status/substatus/activity ID/retry delay), but not exception messages or request/document content; clients receive only a generic error and correlation ID. Request/response bodies, query strings, headers, credentials, email/phone/user/order/customer IDs, and document contents are deliberately not logged. Avoid enabling ASP.NET HTTP body/header logging or verbose Cosmos/EF command logging in production; review any new log fields for PII/secrets before adding them. JSON console output works for local development and container stdout collection.

For this demo, use **Grafana Loki + Grafana + Grafana Alloy**. The ready-to-run local stack is in `observability/`; Alloy accepts OpenTelemetry Protocol (OTLP) logs from the API and forwards them to Loki, and Grafana is provisioned with Loki as its default data source. This avoids Docker socket access and keeps the app independent of the log store. Loki indexes stream labels rather than every log line, so only the service name is a label; correlation and trace IDs remain searchable log fields. The stack is bound to localhost, stores data in Docker volumes, and retains logs for seven days.

Start the stack from the repository root. Set a strong local Grafana password first; Compose requires it and does not provide a built-in default:

```powershell
$env:GRAFANA_ADMIN_PASSWORD = Read-Host "Choose a strong local Grafana admin password"
docker compose -f observability/docker-compose.yml up -d
```

Grafana is at `http://localhost:3000`; sign in as `admin` using the password you entered. Start the API with OTLP export enabled. From the repository root, this launch profile enables it automatically:

```powershell
dotnet run --project src/IplMerchandise.Api --launch-profile grafana-http
```

In Visual Studio, select the `https`, `grafana-http`, or `grafana-https` launch profile before starting the API; the `https` profile now also exports logs to Grafana. Alternatively, set `OpenTelemetry__Logging__Enabled=true`, `OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4318`, and `OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf` in the API process environment. Keep the observability stack running and make an API request; if the API fails during startup, fix its required local dependencies/secrets first. Console JSON logging remains enabled. OTLP export is opt-in and disabled by default for the ordinary `http` profile, so it works as before when the observability stack is stopped. In Grafana Explore, select Loki, choose a recent time range (for example, Last 15 minutes), and query `{service_name="ipl-merchandise-api"}`; then search the log body/attributes for a `CorrelationId`. Stop the stack with `docker compose -f observability/docker-compose.yml down`; this keeps persisted logs. To delete the saved logs and Grafana state as well, add `-v` (destructive).

For shared or production deployments, replace the demo Grafana password, secure the OTLP receiver, configure authenticated/network-restricted access, and move Loki storage/retention to match operational requirements. See the [Loki overview](https://grafana.com/docs/loki/latest/get-started/overview/), [Grafana Alloy documentation](https://grafana.com/docs/alloy/latest/), and [OpenTelemetry .NET logs guide](https://opentelemetry.io/docs/languages/dotnet/logs/).

### Build and test

```powershell
dotnet restore
dotnet build
dotnet test
```

### Frontend development

Start the API in a separate terminal after configuring the local services and User Secrets:

```powershell
dotnet run --project src/IplMerchandise.Api
```

Then start the frontend:

```powershell
Set-Location frontend
npm ci
npm run dev
```

The frontend defaults to `https://localhost:7163` for the API. Set `VITE_API_BASE_URL` in a local `frontend/.env.local` file to use another API origin. Frontend checks:

```powershell
npm test
npm run lint
npm run build
```
