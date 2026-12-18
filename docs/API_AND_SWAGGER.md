# API Reference & Swagger Guide

## Swagger / OpenAPI

Swagger is configured in `Rozetka.Api/Program.cs` using **Swashbuckle.AspNetCore (`11.0.1`)** with XML documentation comments enabled in `Rozetka.Api.csproj`.

- **Swagger UI:** `http://localhost:5190/swagger`
- **OpenAPI Specification:** `http://localhost:5190/swagger/v1/swagger.json`
- **Availability:** Enabled automatically in `Development` environment. To enable it in other environments, set `"Swagger": { "Enabled": true }` in configuration.
- **Teammate Auth Endpoints:** Any Login / Register / Account controllers added by teammates will automatically appear in Swagger UI alongside the Catalog endpoints. Because the app uses ASP.NET Core Identity cookie authentication, signing in via the Login endpoint in Swagger UI automatically sends the session cookie on subsequent Swagger requests.

## Authorization & Roles

The project uses roles defined in `Rozetka.Domain.Security.Roles`:
- **Public (`[AllowAnonymous]`)**: Read-only browsing of categories and active products.
- **Admin (`[Authorize(Roles = Roles.Admin)]`)**: Create, update, stock updates, delete operations, and viewing inactive products (`includeInactive=true`).
- **Buyer (`Roles.Buyer`)**: Can browse the catalog; receives `403 Forbidden` on Admin endpoints.
- **Unauthenticated**: Receives `401 Unauthorized` on protected endpoints (configured in `DependencyInjection.cs` so API responses never redirect to an HTML login page).

## Standardized Error Responses

`ExceptionHandlingMiddleware` maps domain exceptions to RFC 7807 `ProblemDetails` (`application/problem+json`):

| Exception | HTTP Status | Meaning |
| --- | --- | --- |
| `DomainValidationException` | `400 Bad Request` | Invalid field values, invalid price range, or deleting a non-empty category |
| `EntityNotFoundException` | `404 Not Found` | Requested category or product does not exist (or is inactive for non-admins) |
| `DuplicateEntityException` | `409 Conflict` | Category or product slug already exists |
| Unhandled `Exception` | `500 Internal Server Error` | Unexpected server error (logged with request method and path) |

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
