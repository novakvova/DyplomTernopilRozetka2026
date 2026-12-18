using Moq;
using Rozetka.Application.Catalog;
using Rozetka.Application.Catalog.Models;
using Rozetka.Domain.Entities;
using Rozetka.Domain.Exceptions;
using Xunit;

namespace Rozetka.UnitTests.Application
{
    public class CategoryServiceTests
    {
        private readonly Mock<ICategoryRepository> _repositoryMock = new();
        private readonly CategoryService _sut;

        public CategoryServiceTests()
        {
            _sut = new CategoryService(_repositoryMock.Object);
        }

        [Fact]
        public async Task CreateAsync_WhenSlugNotProvided_GeneratesSlugFromNameAndSaves()
        {
            _repositoryMock
                .Setup(r => r.ExistsBySlugAsync("gaming-laptops", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var command = new CreateCategoryCommand("Gaming Laptops", null, "Powerful portable PCs");

            var created = await _sut.CreateAsync(command, CancellationToken.None);

            Assert.Equal("Gaming Laptops", created.Name);
            Assert.Equal("gaming-laptops", created.Slug);
            _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WhenSlugAlreadyExists_ThrowsDuplicateEntityException()
        {
            _repositoryMock
                .Setup(r => r.ExistsBySlugAsync("laptops", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var command = new CreateCategoryCommand("Laptops", "laptops", null);

            await Assert.ThrowsAsync<DuplicateEntityException>(() => _sut.CreateAsync(command, CancellationToken.None));
            _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetByIdAsync_WhenMissing_ThrowsEntityNotFoundException()
        {
            _repositoryMock
                .Setup(r => r.GetByIdAsync(42, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Category?)null);

            await Assert.ThrowsAsync<EntityNotFoundException>(() => _sut.GetByIdAsync(42, CancellationToken.None));
        }

        [Fact]
        public async Task DeleteAsync_WhenCategoryHasProducts_ThrowsDomainValidationException()
        {
            var existing = Category.Create("Laptops", "laptops", null);
            _repositoryMock
                .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existing);
            _repositoryMock
                .Setup(r => r.HasProductsAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            await Assert.ThrowsAsync<DomainValidationException>(() => _sut.DeleteAsync(1, CancellationToken.None));
            _repositoryMock.Verify(r => r.DeleteAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task DeleteAsync_WhenCategoryIsEmpty_DeletesCategory()
        {
            var existing = Category.Create("Laptops", "laptops", null);
            _repositoryMock
                .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(existing);
            _repositoryMock
                .Setup(r => r.HasProductsAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            await _sut.DeleteAsync(1, CancellationToken.None);

            _repositoryMock.Verify(r => r.DeleteAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
