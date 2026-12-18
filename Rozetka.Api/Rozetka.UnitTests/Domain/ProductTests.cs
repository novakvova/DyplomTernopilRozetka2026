using Rozetka.Domain.Entities;
using Rozetka.Domain.Exceptions;
using Xunit;

namespace Rozetka.UnitTests.Domain
{
    public class ProductTests
    {
        [Fact]
        public void Create_WithValidData_InitializesAndRoundsPrice()
        {
            var product = Product.Create(
                "  MacBook Pro 14  ",
                "MACBOOK-PRO-14",
                "  M-series laptop  ",
                1999.995m,
                10,
                "https://cdn.example.com/macbook.jpg",
                true,
                1);

            Assert.Equal("MacBook Pro 14", product.Name);
            Assert.Equal("macbook-pro-14", product.Slug);
            Assert.Equal("M-series laptop", product.Description);
            Assert.Equal(2000.00m, product.Price);
            Assert.Equal(10, product.StockQuantity);
            Assert.True(product.IsInStock);
            Assert.Equal(1, product.CategoryId);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-10.5)]
        public void Create_WithNonPositivePrice_ThrowsDomainValidationException(decimal invalidPrice)
        {
            Assert.Throws<DomainValidationException>(() =>
                Product.Create("Phone", "phone", null, invalidPrice, 5, null, true, 1));
        }

        [Fact]
        public void Create_WithNegativeStock_ThrowsDomainValidationException()
        {
            Assert.Throws<DomainValidationException>(() =>
                Product.Create("Phone", "phone", null, 500m, -1, null, true, 1));
        }

        [Theory]
        [InlineData("not-a-url")]
        [InlineData("ftp://example.com/image.png")]
        public void Create_WithInvalidImageUrl_ThrowsDomainValidationException(string invalidUrl)
        {
            Assert.Throws<DomainValidationException>(() =>
                Product.Create("Phone", "phone", null, 500m, 5, invalidUrl, true, 1));
        }

        [Fact]
        public void AdjustStock_WhenSufficient_UpdatesStockQuantity()
        {
            var product = Product.Create("Phone", "phone", null, 500m, 5, null, true, 1);

            product.AdjustStock(-3);

            Assert.Equal(2, product.StockQuantity);
            Assert.True(product.IsInStock);
        }

        [Fact]
        public void AdjustStock_WhenResultWouldBeNegative_ThrowsDomainValidationException()
        {
            var product = Product.Create("Phone", "phone", null, 500m, 2, null, true, 1);

            Assert.Throws<DomainValidationException>(() => product.AdjustStock(-3));
        }

        [Fact]
        public void Deactivate_SetsIsInStockToFalseEvenWithPositiveStock()
        {
            var product = Product.Create("Phone", "phone", null, 500m, 10, null, true, 1);

            product.Deactivate();

            Assert.False(product.IsActive);
            Assert.False(product.IsInStock);
        }
    }
}
