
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

Build the solution:

```powershell
dotnet restore
dotnet build
dotnet test
```
