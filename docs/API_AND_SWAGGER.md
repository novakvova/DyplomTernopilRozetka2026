# API Reference & Swagger Guide

## Swagger / OpenAPI

Swagger is configured in `Rozetka.Api/Program.cs` using **Swashbuckle.AspNetCore (`11.0.1`)** with XML documentation comments enabled in `Rozetka.Api.csproj`.

- **Swagger UI:** `http://localhost:5190/swagger`
- **OpenAPI Specification:** `http://localhost:5190/swagger/v1/swagger.json`
- **Availability:** Enabled automatically in `Development` environment. To enable it in other environments, set `"Swagger": { "Enabled": true }` in configuration.
- **Authorize button:** call `POST /api/account/login` (or `register`), copy `token` from the response, click **Authorize** and paste it (without the word `Bearer`). Swagger then sends `Authorization: Bearer {token}` with every request.

## Authorization & Roles

The project uses roles defined in `Rozetka.Domain.Security.Roles`:
- **Public (`[AllowAnonymous]`)**: Read-only browsing of categories and active products.
- **Admin (`[Authorize(Roles = Roles.Admin)]`)**: Create, update, stock updates, delete operations, and viewing inactive products (`includeInactive=true`).
- **Buyer (`Roles.Buyer`)**: Can browse the catalog; receives `403 Forbidden` on Admin endpoints.
- **Unauthenticated**: Receives `401 Unauthorized` on protected endpoints.

Authentication is **JWT Bearer** (configured in `Rozetka.Api/DependencyInjection.cs`). The token carries the claims `id`, `email`, `name`, `image` and `roles` (one per role), is signed with `Jwt:Key` (`appsettings.json`; override with the env var `Jwt__Key` in deployment) and lives `Jwt:AccessTokenLifetimeMinutes` (7 days by default).

## Standardized Error Responses

`ExceptionHandlingMiddleware` maps domain exceptions to RFC 7807 `ProblemDetails` (`application/problem+json`):

| Exception | HTTP Status | Meaning |
| --- | --- | --- |
| `DomainValidationException` | `400 Bad Request` | Invalid field values, invalid price range, or deleting a non-empty category |
| `EntityNotFoundException` | `404 Not Found` | Requested category or product does not exist (or is inactive for non-admins) |
| `DuplicateEntityException` | `409 Conflict` | Category or product slug already exists, or the email is already registered |
| `AuthenticationFailedException` | `401 Unauthorized` | Wrong email/password, account locked after 5 failed attempts, or Google rejected the token |
| `AccountBlockedException` | `403 Forbidden` | The account is blocked by an admin |
| `ExternalServiceException` | `503 Service Unavailable` | The password reset email could not be sent |
| Unhandled `Exception` | `500 Internal Server Error` | Unexpected server error (logged with request method and path) |

---

## Account API (`/api/account`)

| Method | Route | Access | Description |
| --- | --- | --- | --- |
| `POST` | `/api/account/register` | Public | Register a buyer; returns `{ token, expiresAtUtc }` |
| `POST` | `/api/account/login` | Public | Sign in with email and password; 5 wrong passwords lock the account for 15 minutes |
| `POST` | `/api/account/google-login` | Public | Sign in with a Google OAuth **access token** (`{ "token": "..." }`); the first sign-in creates a buyer, an existing account with the same verified email gets Google linked |
| `POST` | `/api/account/forgot-password` | Public | Email a reset link `{ClientUrl}/reset-password?email=...&token=...`; same answer for unknown emails |
| `POST` | `/api/account/reset-password` | Public | Set a new password with `email` and `token` from the link (valid 3 hours) |
| `GET` | `/api/account/profile` | Signed in | Current user's profile (`id`, `email`, names, phone, `avatarUrl`, `emailConfirmed`, `createdAtUtc`, `roles`) |
| `PUT` | `/api/account/profile` | Signed in | Update `firstName`, `lastName`, `phoneNumber` |

Password rules (register and reset): 8–100 characters with an uppercase and a lowercase Latin letter, a digit and a special character. Validation errors come back as `ValidationProblemDetails` (`400`) with Ukrainian messages.

### Configuration

| Key | Where | Purpose |
| --- | --- | --- |
| `Jwt:Key` | `appsettings.json`; env `Jwt__Key` in deployment | Signing key, at least 32 bytes. Startup fails without it. The value in the public repo is for development only |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:AccessTokenLifetimeMinutes` | `appsettings.json` | Token settings |
| `Google:ClientId` | `appsettings.json` | Optional. When set, Google access tokens must be issued to this client |
| `Smtp:Host`, `Smtp:Port`, `Smtp:UseSsl`, `Smtp:From`, `Smtp:DisplayName` | `appsettings.json` / user-secrets | Mail server for reset emails |
| `Smtp:UserName`, `Smtp:Password` | user-secrets / env | SMTP credentials |
| `ClientUrl` | `appsettings.json` | React client address used in the reset link |
| `Cors:AllowedOrigins` | `appsettings.json` | Origins allowed to call the API from a browser |

Without `Smtp:Host` in Development the reset link is written to the API log instead of being emailed.

---

## Categories API (`/api/categories`)

| Method | Route | Access | Description |
| --- | --- | --- | --- |
| `GET` | `/api/categories` | Public | List all categories ordered by name |
| `GET` | `/api/categories/{id}` | Public | Get a category by numeric ID |
| `GET` | `/api/categories/by-slug/{slug}` | Public | Get a category by URL slug |
| `POST` | `/api/categories` | Admin | Create a new category (slug auto-generated from name if omitted) |
| `PUT` | `/api/categories/{id}` | Admin | Update an existing category |
| `DELETE` | `/api/categories/{id}` | Admin | Delete an empty category (`400` if it still has products) |

### Example `POST /api/categories`
```json
{
  "name": "Gaming Laptops",
  "slug": "gaming-laptops",
  "description": "High-performance portable computers"
}
```

---

## Products API (`/api/products`)

| Method | Route | Access | Description |
| --- | --- | --- | --- |
| `GET` | `/api/products` | Public | Search, filter, sort, and paginate products |
| `GET` | `/api/products/{id}` | Public | Get a product by numeric ID (inactive products visible to Admins only) |
| `GET` | `/api/products/by-slug/{slug}` | Public | Get a product by URL slug (inactive products visible to Admins only) |
| `POST` | `/api/products` | Admin | Create a new product |
| `PUT` | `/api/products/{id}` | Admin | Update an existing product |
| `PATCH` | `/api/products/{id}/stock` | Admin | Update only the product's stock quantity |
| `DELETE` | `/api/products/{id}` | Admin | Delete a product |

### Query Parameters for `GET /api/products`

| Parameter | Type | Default | Description |
| --- | --- | --- | --- |
| `search` | `string?` | `null` | Case-insensitive match against product name and description |
| `categoryId` | `int?` | `null` | Filter by category ID |
| `minPrice` | `decimal?` | `null` | Inclusive minimum price |
| `maxPrice` | `decimal?` | `null` | Inclusive maximum price |
| `inStockOnly` | `bool?` | `null` | When `true`, only returns products with `StockQuantity > 0` |
| `includeInactive` | `bool` | `false` | Honored only for `Admin` users; ignored for anonymous/Buyer requests |
| `sortBy` | `enum` | `Newest` | `Newest`, `PriceAsc`, `PriceDesc`, `NameAsc`, `NameDesc` |
| `page` | `int` | `1` | 1-based page index |
| `pageSize` | `int` | `20` | Items per page (clamped to `1..100`) |

### Example `POST /api/products`
```json
{
  "name": "ThinkPad X1 Carbon",
  "slug": "thinkpad-x1-carbon",
  "description": "14-inch business ultrabook",
  "price": 1799.99,
  "stockQuantity": 15,
  "imageUrl": "https://example.com/images/x1-carbon.jpg",
  "isActive": true,
  "categoryId": 1
}
```
