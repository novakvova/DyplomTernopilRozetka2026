using System.Net;
using System.Net.Http.Json;
using Rozetka.Api.Contracts.Catalog;
using Rozetka.IntegrationTests.Infrastructure;
using Xunit;

namespace Rozetka.IntegrationTests.Endpoints
{
    public class CategoriesEndpointsTests
    {
        [Fact]
        public async Task CreateCategory_WithoutAuth_ReturnsUnauthorized()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();

            var response = await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest("Laptops"));

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task CreateCategory_AsBuyer_ReturnsForbidden()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateBuyerClient();

            var response = await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest("Laptops"));

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task CategoryCrudLifecycle_AsAdmin_WorksEndToEnd()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var adminClient = factory.CreateAdminClient();
            using var anonymousClient = factory.CreateAnonymousClient();

            // Create
            var createResponse = await adminClient.PostAsJsonAsync(
                "/api/categories",
                new CreateCategoryRequest("Gaming Laptops", null, "High performance laptops"));

            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
            var created = await createResponse.Content.ReadFromJsonAsync<CategoryResponse>();
            Assert.NotNull(created);
            Assert.Equal("gaming-laptops", created!.Slug);

            // Duplicate slug -> 409 Conflict
            var duplicateResponse = await adminClient.PostAsJsonAsync(
                "/api/categories",
                new CreateCategoryRequest("Gaming Laptops", "gaming-laptops", null));
            Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

            // Public GET by slug
            var bySlug = await anonymousClient.GetFromJsonAsync<CategoryResponse>("/api/categories/by-slug/gaming-laptops");
            Assert.NotNull(bySlug);
            Assert.Equal(created.Id, bySlug!.Id);

            // Update
            var updateResponse = await adminClient.PutAsJsonAsync(
                $"/api/categories/{created.Id}",
                new UpdateCategoryRequest("Laptops & Ultrabooks", "laptops", "Updated description"));
            Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
            var updated = await updateResponse.Content.ReadFromJsonAsync<CategoryResponse>();
            Assert.Equal("laptops", updated!.Slug);

            // Delete
            var deleteResponse = await adminClient.DeleteAsync($"/api/categories/{created.Id}");
            Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

            // Verify 404 after delete
            var afterDelete = await anonymousClient.GetAsync($"/api/categories/{created.Id}");
            Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
        }
    }
}
