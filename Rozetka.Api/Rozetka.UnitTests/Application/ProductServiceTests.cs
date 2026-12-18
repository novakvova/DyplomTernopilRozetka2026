using Moq;
using Rozetka.Application.Catalog;
using Rozetka.Application.Catalog.Models;
using Rozetka.Domain.Entities;
using Rozetka.Domain.Exceptions;
using Xunit;

namespace Rozetka.UnitTests.Application
{
    public class ProductServiceTests
    {
        private readonly Mock<IProductRepository> _productRepositoryMock = new();
        private readonly Mock<ICategoryRepository> _categoryRepositoryMock = new();
        private readonly ProductService _sut;

        public ProductServiceTests()
        {
            _sut = new ProductService(_productRepositoryMock.Object, _categoryRepositoryMock.Object);
        }

        [Fact]
        public async Task SearchAsync_WithMinPriceGreaterThanMaxPrice_ThrowsDomainValidationException()
        {
            var query = new ProductQuery(MinPrice: 500m, MaxPrice: 100m);

            await Assert.ThrowsAsync<DomainValidationException>(() => _sut.SearchAsync(query, CancellationToken.None));
        }

        [Fact]
        public async Task SearchAsync_ClampsOutOfRangePageAndPageSize()
        {
            ProductQuery? captured = null;
            _productRepositoryMock
                .Setup(r => r.SearchAsync(It.IsAny<ProductQuery>(), It.IsAny<CancellationToken>()))
                .Callback<ProductQuery, CancellationToken>((q, _) => captured = q)
                .ReturnsAsync((Array.Empty<Product>(), 0));

            var result = await _sut.SearchAsync(
                new ProductQuery(Search: "  phone  ", Page: -5, PageSize: 999),
                CancellationToken.None);

            Assert.NotNull(captured);
            Assert.Equal("phone", captured!.Search);
            Assert.Equal(1, captured.Page);
            Assert.Equal(ProductService.MaxPageSize, captured.PageSize);
            Assert.Equal(1, result.Page);
            Assert.Equal(ProductService.MaxPageSize, result.PageSize);
        }

        [Fact]
        public async Task GetByIdAsync_WhenProductInactiveAndIncludeInactiveFalse_ThrowsEntityNotFoundException()
        {
            var inactive = Product.Create("Hidden Item", "hidden-item", null, 100m, 5, null, false, 1);
            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
                .ReturnsAsync(inactive);

            await Assert.ThrowsAsync<EntityNotFoundException>(() =>
                _sut.GetByIdAsync(10, includeInactive: false, CancellationToken.None));
        }

        [Fact]
        public async Task GetByIdAsync_WhenProductInactiveAndIncludeInactiveTrue_ReturnsProduct()
        {
            var inactive = Product.Create("Hidden Item", "hidden-item", null, 100m, 5, null, false, 1);
            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
                .ReturnsAsync(inactive);

            var product = await _sut.GetByIdAsync(10, includeInactive: true, CancellationToken.None);

            Assert.Equal("Hidden Item", product.Name);
        }

        [Fact]
        public async Task CreateAsync_WhenCategoryDoesNotExist_ThrowsEntityNotFoundException()
        {
            _categoryRepositoryMock
                .Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Category?)null);

            var command = new CreateProductCommand("Mouse", null, null, 49.99m, 10, null, true, 99);

            await Assert.ThrowsAsync<EntityNotFoundException>(() => _sut.CreateAsync(command, CancellationToken.None));
        }

        [Fact]
        public async Task CreateAsync_WhenSlugExists_ThrowsDuplicateEntityException()
        {
            _categoryRepositoryMock
                .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Category.Create("Accessories", "accessories", null));
            _productRepositoryMock
                .Setup(r => r.ExistsBySlugAsync("wireless-mouse", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var command = new CreateProductCommand("Wireless Mouse", null, null, 49.99m, 10, null, true, 1);

            await Assert.ThrowsAsync<DuplicateEntityException>(() => _sut.CreateAsync(command, CancellationToken.None));
        }

        [Fact]
        public async Task UpdateStockAsync_WithValidStock_UpdatesAndSaves()
        {
            var existing = Product.Create("Keyboard", "keyboard", null, 120m, 5, null, true, 1);
            _productRepositoryMock
                .Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existing);

            var updated = await _sut.UpdateStockAsync(3, 25, CancellationToken.None);

            Assert.Equal(25, updated.StockQuantity);
            _productRepositoryMock.Verify(r => r.UpdateAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
