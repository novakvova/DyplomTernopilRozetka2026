using System.Net;
using System.Text.Json;
using Rozetka.IntegrationTests.Infrastructure;
using Xunit;

namespace Rozetka.IntegrationTests.Endpoints
{
    public class SwaggerEndpointsTests
    {
        [Fact]
        public async Task SwaggerJson_ReturnsValidOpenApiDocumentWithCatalogPaths()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();

            var response = await client.GetAsync("/swagger/v1/swagger.json");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);

            Assert.Equal("Rozetka API", doc.RootElement.GetProperty("info").GetProperty("title").GetString());

            var paths = doc.RootElement.GetProperty("paths");
            Assert.True(paths.TryGetProperty("/api/Categories", out _) || paths.TryGetProperty("/api/categories", out _));
            Assert.True(paths.TryGetProperty("/api/Products", out _) || paths.TryGetProperty("/api/products", out _));
        }

        [Fact]
        public async Task SwaggerUi_ReturnsOk()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();

            var response = await client.GetAsync("/swagger/index.html");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
