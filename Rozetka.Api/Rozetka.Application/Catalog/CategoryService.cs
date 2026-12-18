using Rozetka.Application.Catalog.Models;
using Rozetka.Domain.Entities;
using Rozetka.Domain.Exceptions;

namespace Rozetka.Application.Catalog
{
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        public Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken) =>
            _categoryRepository.GetAllAsync(cancellationToken);

        public async Task<Category> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
            if (category is null)
            {
                throw new EntityNotFoundException(nameof(Category), id);
            }

            return category;
        }

        public async Task<Category> GetBySlugAsync(string slug, CancellationToken cancellationToken)
        {
            var normalizedSlug = SlugGenerator.Generate(slug);
            if (string.IsNullOrWhiteSpace(normalizedSlug))
            {
                throw new DomainValidationException("Category slug is required.");
            }

            var category = await _categoryRepository.GetBySlugAsync(normalizedSlug, cancellationToken);
            if (category is null)
            {
                throw new EntityNotFoundException(nameof(Category), normalizedSlug);
            }

            return category;
        }

        public async Task<Category> CreateAsync(CreateCategoryCommand command, CancellationToken cancellationToken)
        {
            var slug = ResolveSlug(command.Slug, command.Name);

            if (await _categoryRepository.ExistsBySlugAsync(slug, excludeId: null, cancellationToken))
            {
                throw new DuplicateEntityException($"A category with slug '{slug}' already exists.");
            }

            var category = Category.Create(command.Name, slug, command.Description);
            await _categoryRepository.AddAsync(category, cancellationToken);
            return category;
        }

        public async Task<Category> UpdateAsync(int id, UpdateCategoryCommand command, CancellationToken cancellationToken)
        {
            var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
            if (category is null)
            {
                throw new EntityNotFoundException(nameof(Category), id);
            }

            var slug = ResolveSlug(command.Slug, command.Name);
            if (await _categoryRepository.ExistsBySlugAsync(slug, excludeId: id, cancellationToken))
            {
                throw new DuplicateEntityException($"A category with slug '{slug}' already exists.");
            }

            category.Update(command.Name, slug, command.Description);
            await _categoryRepository.UpdateAsync(category, cancellationToken);
            return category;
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken)
        {
            var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
            if (category is null)
            {
                throw new EntityNotFoundException(nameof(Category), id);
            }

            if (await _categoryRepository.HasProductsAsync(id, cancellationToken))
            {
                throw new DomainValidationException(
                    $"Category '{category.Name}' cannot be deleted because it still contains products.");
            }

            await _categoryRepository.DeleteAsync(category, cancellationToken);
        }

        private static string ResolveSlug(string? requestedSlug, string name)
        {
            var source = string.IsNullOrWhiteSpace(requestedSlug) ? name : requestedSlug;
            var slug = SlugGenerator.Generate(source);
            if (string.IsNullOrWhiteSpace(slug))
            {
                throw new DomainValidationException("A valid slug could not be generated from the provided name or slug.");
            }

            return slug;
        }
    }
}
