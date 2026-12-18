using Rozetka.Application.Catalog;
using Xunit;

namespace Rozetka.UnitTests.Application
{
    public class SlugGeneratorTests
    {
        [Theory]
        [InlineData("Gaming Laptops", "gaming-laptops")]
        [InlineData("  Smartphones & Tablets!  ", "smartphones-tablets")]
        [InlineData("USB-C_Hub/Dock", "usb-c-hub-dock")]
        [InlineData("Multiple   Spaces---Here", "multiple-spaces-here")]
        [InlineData("", "")]
        [InlineData("   ", "")]
        public void Generate_NormalizesExpectedSlug(string input, string expected)
        {
            var result = SlugGenerator.Generate(input);

            Assert.Equal(expected, result);
        }
    }
}
