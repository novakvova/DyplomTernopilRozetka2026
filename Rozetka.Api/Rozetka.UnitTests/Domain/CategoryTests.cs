using Rozetka.Domain.Entities;
using Rozetka.Domain.Exceptions;
using Xunit;

namespace Rozetka.UnitTests.Domain
{
    public class CategoryTests
    {
        [Fact]
        public void Create_WithValidData_TrimsAndNormalizesFields()
        {
            var now = new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

            var category = Category.Create("  Laptops  ", "  LAPTOPS  ", "  Portable computers  ", now);

            Assert.Equal("Laptops", category.Name);
            Assert.Equal("laptops", category.Slug);
            Assert.Equal("Portable computers", category.Description);
            Assert.Equal(now, category.CreatedAtUtc);
            Assert.Equal(now, category.UpdatedAtUtc);
        }

        [Fact]
        public void Create_WithWhitespaceDescription_SetsDescriptionToNull()
        {
            var category = Category.Create("Phones", "phones", "   ");

            Assert.Null(category.Description);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Create_WithEmptyName_ThrowsDomainValidationException(string invalidName)
        {
            Assert.Throws<DomainValidationException>(() => Category.Create(invalidName, "valid-slug", null));
        }

        [Fact]
        public void Create_WithNameTooLong_ThrowsDomainValidationException()
        {
            var longName = new string('a', Category.NameMaxLength + 1);

            Assert.Throws<DomainValidationException>(() => Category.Create(longName, "valid-slug", null));
        }

        [Fact]
        public void Update_WithValidData_UpdatesFieldsAndTimestamp()
        {
            var created = new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);
            var updated = new DateTime(2026, 12, 17, 15, 0, 0, DateTimeKind.Utc);
            var category = Category.Create("Laptops", "laptops", "Old", created);

            category.Update("Gaming Laptops", "gaming-laptops", "High-performance laptops", updated);

            Assert.Equal("Gaming Laptops", category.Name);
            Assert.Equal("gaming-laptops", category.Slug);
            Assert.Equal("High-performance laptops", category.Description);
            Assert.Equal(created, category.CreatedAtUtc);
            Assert.Equal(updated, category.UpdatedAtUtc);
        }
    }
}
