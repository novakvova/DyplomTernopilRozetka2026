# Rozetka.Api — E-Commerce Backend

Backend REST API for the **Rozetka** diploma project, built with **ASP.NET Core (.NET 10)**, **Entity Framework Core (PostgreSQL)**, **ASP.NET Core Identity**, **Swagger / OpenAPI**, and **xUnit** automated tests following **Clean Architecture**.

## Solution Structure

```text
Rozetka.Api/
├── Rozetka.Domain/            # Pure domain entities (Category, Product), Roles, domain exceptions
├── Rozetka.Application/       # Business logic services, repository interfaces, queries, DTOs
├── Rozetka.Infrastructure/    # EF Core DbContext, entity configurations, repositories, Identity, DB seeding
├── Rozetka.Api/               # ASP.NET Core Web API controllers, request/response contracts, Swagger, middleware
├── Rozetka.UnitTests/         # xUnit unit tests for Domain entities and Application services
└── Rozetka.IntegrationTests/  # xUnit HTTP integration tests using WebApplicationFactory + InMemory DB
```

## Documentation

- [API & Swagger Guide](docs/API_AND_SWAGGER.md) — Swagger UI setup, endpoints, query parameters, error responses, and auth/role rules.
- [Testing Guide](docs/TESTING.md) — Unit and integration test architecture, database isolation, and test commands.
- [Work Log](docs/WORK_LOG.md) — Summary of implemented server modules, Swagger, tests, and next steps.

## Prerequisites

- **.NET 10 SDK** (all projects target `net10.0`)
- PostgreSQL connection string configured via `ConnectionStrings:RozetkaConnection` (User Secrets or `appsettings.json`)
- Optional `dotnet-ef` CLI tool for creating/applying migrations:
  ```bash
  dotnet tool install --global dotnet-ef
  ```

## Quick Start

1. **Restore & build the solution:**
   ```bash
   dotnet build Rozetka.Api/Rozetka.Api.slnx
   ```

2. **Generate the EF Core migration for the Product Catalog tables (`Categories`, `Products`):**
   ```bash
   dotnet ef migrations add AddCatalog --project Rozetka.Api/Rozetka.Infrastructure/Rozetka.Infrastructure.csproj --startup-project Rozetka.Api/Rozetka.Api/Rozetka.Api.csproj --output-dir Persistence/Migrations
   ```
   *(Migrations are automatically applied at startup by `DbInitializerHostedService` when running against PostgreSQL.)*

3. **Run the API:**
   ```bash
   dotnet run --project Rozetka.Api/Rozetka.Api/Rozetka.Api.csproj
   ```

4. **Open Swagger UI:**
   - Swagger UI: `http://localhost:5190/swagger`
   - OpenAPI JSON: `http://localhost:5190/swagger/v1/swagger.json`

5. **Run all automated tests:**
   ```bash
   dotnet test Rozetka.Api/Rozetka.Api.slnx
   ```
