# Testing Guide

The solution includes two **xUnit** test projects registered in `Rozetka.Api/Rozetka.Api.slnx`:

1. **`Rozetka.UnitTests`** — Fast, isolated unit tests for Domain entities and Application services (no database or HTTP server required).
2. **`Rozetka.IntegrationTests`** — End-to-end HTTP tests against the real ASP.NET Core pipeline using `WebApplicationFactory<Program>`.

## Running Tests

Run the entire test suite (`.NET 10 SDK`):
```bash
dotnet test Rozetka.Api/Rozetka.Api.slnx
```

Run a specific test project:
```bash
dotnet test Rozetka.Api/Rozetka.UnitTests/Rozetka.UnitTests.csproj
dotnet test Rozetka.Api/Rozetka.IntegrationTests/Rozetka.IntegrationTests.csproj
```

---

## Unit Tests (`Rozetka.UnitTests`)

| Test File | Coverage |
| --- | --- |
| `Domain/CategoryTests.cs` | Trimming, slug normalization, empty/whitespace description, name length validation, update timestamp |
| `Domain/ProductTests.cs` | Price rounding, non-positive price rejection, negative stock rejection, HTTP/HTTPS image URL validation, `AdjustStock`, `Deactivate` & `IsInStock` |
| `Application/SlugGeneratorTests.cs` | Slug generation across spaces, punctuation, underscores, slashes, and empty inputs |
| `Application/CategoryServiceTests.cs` | Auto-slug creation, duplicate slug (`DuplicateEntityException`), missing ID (`EntityNotFoundException`), blocking deletion of non-empty categories |
| `Application/AccountServiceTests.cs` | Login (wrong password, lockout, blocked user), registration (duplicate email, store errors), Google sign-in (rejected token, unverified email, linking, new user), forgot/reset password, profile |
| `Application/ProductServiceTests.cs` | Price range validation, pagination clamping (`Page >= 1`, `PageSize <= 100`), inactive product visibility rules, missing category check, duplicate slug check, stock updates |

---

## Integration Tests (`Rozetka.IntegrationTests`)

### Database & Auth Isolation

`RozetkaWebApplicationFactory` configures each test with:
- **Isolated In-Memory Database:** Removes the Npgsql `ApplicationDbContext` registration and registers a unique `UseInMemoryDatabase(...)` per factory instance, so tests **never touch the production Neon PostgreSQL database**.
- **Role Simulation (`TestAuthHandler`):** Overrides the default authentication scheme during tests and inspects the `X-Test-Role` header:
  - `CreateAnonymousClient()` — Unauthenticated (verifies `401 Unauthorized` on protected routes)
  - `CreateBuyerClient()` — Authenticated with `Roles.Buyer` (verifies `403 Forbidden` on Admin routes)
  - `CreateAdminClient()` — Authenticated with `Roles.Admin` (verifies Admin CRUD workflows)
  - A request with an `Authorization` header is forwarded to the real **JWT Bearer** handler, so account tests use real tokens from `/api/account/register` and `/login`.
- **Test settings:** `UseSetting` supplies a dummy connection string and `Jwt:Key`, so the tests run without user-secrets.
- **Fakes:** `FakeAccountEmailSender` captures reset emails (tests read the token from it); `FakeGoogleAuthProvider` maps test tokens to Google users.

### Test Suites

| Test File | Coverage |
| --- | --- |
| `Endpoints/SwaggerEndpointsTests.cs` | Verifies `/swagger/v1/swagger.json` returns `200 OK` with expected API metadata & catalog paths, and `/swagger/index.html` loads cleanly |
| `Endpoints/CategoriesEndpointsTests.cs` | Verifies `401` anonymous, `403` Buyer, full Admin CRUD lifecycle, `409 Conflict` on duplicate slug, public lookup by slug, and `404` after delete |
| `Endpoints/AccountEndpointsTests.cs` | Register + profile with a real JWT, duplicate email `409`, weak password `400`, login `200`/`401`, lockout after 5 failures, blocked user `403`, forgot → reset → login with the new password, Google sign-in, profile update, Buyer JWT gets `403` on Admin endpoints |
| `Endpoints/ProductsEndpointsTests.cs` | Verifies `403` Buyer on create, search/category/price/in-stock filtering, sorting, inactive visibility rules (hidden for public, visible for Admin), non-empty category delete protection (`400`), `PATCH /stock`, and `DELETE` |
