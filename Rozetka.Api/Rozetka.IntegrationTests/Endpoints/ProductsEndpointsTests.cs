using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Rozetka.Api.Contracts.Catalog;
using Rozetka.Api.Contracts.Common;
using Rozetka.IntegrationTests.Infrastructure;
using Xunit;

namespace Rozetka.IntegrationTests.Endpoints
{
    public class ProductsEndpointsTests
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        [Fact]
        public async Task CreateProduct_AsBuyer_ReturnsForbidden()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var buyerClient = factory.CreateBuyerClient();

            var response = await buyerClient.PostAsJsonAsync(
                "/api/products",
                new CreateProductRequest("Test Phone", null, null, 499m, 5, null, true, 1));

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task ProductSearchFilterSortAndVisibility_WorksEndToEnd()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var adminClient = factory.CreateAdminClient();
            using var anonymousClient = factory.CreateAnonymousClient();

            // Seed category
            var categoryResponse = await adminClient.PostAsJsonAsync(
                "/api/categories",
                new CreateCategoryRequest("Smartphones", "smartphones", "Mobile phones"));
            var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryResponse>(JsonOptions);
            Assert.NotNull(category);

            // Seed products (2 active, 1 out of stock, 1 inactive)
            await adminClient.PostAsJsonAsync(
                "/api/products",
                new CreateProductRequest("Pixel 9 Pro", null, "Google flagship phone", 999m, 10, "https://example.com/p9.jpg", true, category!.Id));

            await adminClient.PostAsJsonAsync(
                "/api/products",
                new CreateProductRequest("Budget Phone", null, "Affordable phone", 199m, 0, null, true, category.Id));

            await adminClient.PostAsJsonAsync(
                "/api/products",
                new CreateProductRequest("Unreleased Prototype", null, "Hidden draft", 1499m, 5, null, false, category.Id));

            // Anonymous search with includeInactive=true still hides inactive products
            var publicList = await anonymousClient.GetFromJsonAsync<PagedResponse<ProductResponse>>(
                "/api/products?includeInactive=true&sortBy=PriceAsc",
                JsonOptions);

            Assert.NotNull(publicList);
            Assert.Equal(2, publicList!.TotalCount);
            Assert.Equal("Budget Phone", publicList.Items[0].Name);
            Assert.Equal("Pixel 9 Pro", publicList.Items[1].Name);

            // In-stock filter returns only Pixel 9 Pro
            var inStockList = await anonymousClient.GetFromJsonAsync<PagedResponse<ProductResponse>>(
                $"/api/products?categoryId={category.Id}&inStockOnly=true&minPrice=500&maxPrice=1200",
                JsonOptions);

            Assert.NotNull(inStockList);
            Assert.Single(inStockList!.Items);
            Assert.Equal("Pixel 9 Pro", inStockList.Items[0].Name);

            // Admin with includeInactive=true sees all 3 products
            var adminList = await adminClient.GetFromJsonAsync<PagedResponse<ProductResponse>>(
                "/api/products?includeInactive=true",
                JsonOptions);

            Assert.NotNull(adminList);
            Assert.Equal(3, adminList!.TotalCount);

            // Deleting non-empty category is blocked with 400 Bad Request
            var deleteCategoryResponse = await adminClient.DeleteAsync($"/api/categories/{category.Id}");
            Assert.Equal(HttpStatusCode.BadRequest, deleteCategoryResponse.StatusCode);
        }

        [Fact]
        public async Task UpdateStockAndDeleteProduct_AsAdmin_WorksEndToEnd()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var adminClient = factory.CreateAdminClient();

            var catResp = await adminClient.PostAsJsonAsync(
                "/api/categories",
                new CreateCategoryRequest("Accessories", "accessories", null));
            var category = await catResp.Content.ReadFromJsonAsync<CategoryResponse>(JsonOptions);

            var createResp = await adminClient.PostAsJsonAsync(
                "/api/products",
                new CreateProductRequest("Mechanical Keyboard", null, "RGB switches", 129.99m, 4, null, true, category!.Id));
            Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
            var created = await createResp.Content.ReadFromJsonAsync<ProductResponse>(JsonOptions);
            Assert.NotNull(created);

            // Patch stock
            var patchResp = await adminClient.PatchAsJsonAsync(
                $"/api/products/{created!.Id}/stock",
                new UpdateProductStockRequest(0));
            Assert.Equal(HttpStatusCode.OK, patchResp.StatusCode);
            var patched = await patchResp.Content.ReadFromJsonAsync<ProductResponse>(JsonOptions);
            Assert.Equal(0, patched!.StockQuantity);
            Assert.False(patched.IsInStock);

            // Delete product
            var deleteResp = await adminClient.DeleteAsync($"/api/products/{created.Id}");
            Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);
        }
    }
}
