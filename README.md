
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
- React
- TypeScript

### Testing
- xUnit
- Integration Testing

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

Save the Admin password in a password manager before entering it. Start the API once after setup so startup creates or assigns the Admin account in Identity. After successful startup, remove the bootstrap password from the API secrets store (the Admin account and role assignment remain):

```powershell
dotnet user-secrets remove "AdminBootstrap:Password" --project src/IplMerchandise.Api
```

Enter the configured Admin email/password into Postman only when needed to log in. Never commit or share the generated User Secrets files or live Postman tokens.

### Backend API contracts

The API supports both legacy `/api/...` routes and versioned `/api/v1/...` routes. Existing clients can keep the legacy routes and response shapes; legacy checkout may continue sending its idempotency key in the body, while v1 requires the `Idempotency-Key` header (if both are sent, they must match). Use `/api/v1/products` for continuation-token catalogue paging and `/api/v1/orders` for newest-first customer order paging (`pageSize` 1–100, optional UTC `fromUtc`/`toUtc`). Keep continuation tokens opaque and reuse the same filters between pages. Checkout accepts `acceptedSubtotal` only when the customer confirms the current server-calculated subtotal; it is required when the current subtotal differs from saved cart snapshots, and any supplied value must match the server total. Cart reads return a cart ETag; v1 cart mutations require idempotency keys and current ETag preconditions (use `If-None-Match: *` only for the first add to a cart that does not yet exist). The API derives customer ownership from authenticated claims. Use the checked-in [OpenAPI v1 contract](docs/openapi-v1.yaml), also served as `/openapi/v1.yaml` in Development, as the authoritative contract for client generation. The framework-generated `/openapi/v1.json` is supplementary; it includes JWT security metadata but may not express all state-dependent business rules.

Readiness checks are available at `/health/ready` (Cosmos DB and Identity SQL Server); `/health/live` is a liveness-only probe. An automated hosted worker periodically reconciles durable incomplete checkout workflows. See [Backend design and operational assumptions](docs/BACKEND-DESIGN.md) for partitioning, concurrency and known limitations.

### Build and test

```powershell
dotnet restore
dotnet build
dotnet test
```
