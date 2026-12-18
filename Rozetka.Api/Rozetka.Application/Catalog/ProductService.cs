using Rozetka.Application.Catalog.Models;
using Rozetka.Application.Common;
using Rozetka.Domain.Entities;
using Rozetka.Domain.Exceptions;

namespace Rozetka.Application.Catalog
{
    public class ProductService : IProductService
    {
        public const int MaxPageSize = 100;
        public const int DefaultPageSize = 20;

        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;

        public ProductService(IProductRepository productRepository, ICategoryRepository categoryRepository)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
        }

        public async Task<PagedResult<Product>> SearchAsync(ProductQuery query, CancellationToken cancellationToken)
        {
            if (query.MinPrice is < 0 || query.MaxPrice is < 0)
            {
                throw new DomainValidationException("Price filters cannot be negative.");
            }

            if (query.MinPrice.HasValue && query.MaxPrice.HasValue && query.MinPrice > query.MaxPrice)
            {
                throw new DomainValidationException("MinPrice cannot be greater than MaxPrice.");
            }

            var normalizedPage = query.Page < 1 ? 1 : query.Page;
            var normalizedPageSize = query.PageSize switch
            {
                <= 0 => DefaultPageSize,
                > MaxPageSize => MaxPageSize,
                _ => query.PageSize
            };

            var normalizedQuery = query with
            {
                Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
                Page = normalizedPage,
                PageSize = normalizedPageSize
            };

            var (items, totalCount) = await _productRepository.SearchAsync(normalizedQuery, cancellationToken);
            return new PagedResult<Product>(items, totalCount, normalizedPage, normalizedPageSize);
        }

        public async Task<Product> GetByIdAsync(int id, bool includeInactive, CancellationToken cancellationToken)
        {
            var product = await _productRepository.GetByIdAsync(id, cancellationToken);
            if (product is null || (!includeInactive && !product.IsActive))
            {
                throw new EntityNotFoundException(nameof(Product), id);
            }

            return product;
        }

        public async Task<Product> GetBySlugAsync(string slug, bool includeInactive, CancellationToken cancellationToken)
        {
            var normalizedSlug = SlugGenerator.Generate(slug);
            if (string.IsNullOrWhiteSpace(normalizedSlug))
            {
                throw new DomainValidationException("Product slug is required.");
            }

            var product = await _productRepository.GetBySlugAsync(normalizedSlug, cancellationToken);
            if (product is null || (!includeInactive && !product.IsActive))
            {
                throw new EntityNotFoundException(nameof(Product), normalizedSlug);
            }

            return product;
        }

        public async Task<Product> CreateAsync(CreateProductCommand command, CancellationToken cancellationToken)
        {
            var category = await _categoryRepository.GetByIdAsync(command.CategoryId, cancellationToken);
            if (category is null)
            {
                throw new EntityNotFoundException(nameof(Category), command.CategoryId);
            }

            var slug = ResolveSlug(command.Slug, command.Name);
            if (await _productRepository.ExistsBySlugAsync(slug, excludeId: null, cancellationToken))
            {
                throw new DuplicateEntityException($"A product with slug '{slug}' already exists.");
            }

            var product = Product.Create(
                command.Name,
                slug,
                command.Description,
                command.Price,
                command.StockQuantity,
                command.ImageUrl,
                command.IsActive,
                command.CategoryId);

            await _productRepository.AddAsync(product, cancellationToken);
            return await _productRepository.GetByIdAsync(product.Id, cancellationToken) ?? product;
        }

        public async Task<Product> UpdateAsync(int id, UpdateProductCommand command, CancellationToken cancellationToken)
        {
            var product = await _productRepository.GetByIdAsync(id, cancellationToken);
            if (product is null)
            {
                throw new EntityNotFoundException(nameof(Product), id);
            }

            var category = await _categoryRepository.GetByIdAsync(command.CategoryId, cancellationToken);
            if (category is null)
            {
                throw new EntityNotFoundException(nameof(Category), command.CategoryId);
            }

            var slug = ResolveSlug(command.Slug, command.Name);
            if (await _productRepository.ExistsBySlugAsync(slug, excludeId: id, cancellationToken))
            {
                throw new DuplicateEntityException($"A product with slug '{slug}' already exists.");
            }

            product.Update(
                command.Name,
                slug,
                command.Description,
                command.Price,
                command.StockQuantity,
                command.ImageUrl,
                command.IsActive,
                command.CategoryId);

            await _productRepository.UpdateAsync(product, cancellationToken);
            return await _productRepository.GetByIdAsync(product.Id, cancellationToken) ?? product;
        }

        public async Task<Product> UpdateStockAsync(int id, int stockQuantity, CancellationToken cancellationToken)
        {
            var product = await _productRepository.GetByIdAsync(id, cancellationToken);
            if (product is null)
            {
                throw new EntityNotFoundException(nameof(Product), id);
            }

            product.SetStockQuantity(stockQuantity);
            await _productRepository.UpdateAsync(product, cancellationToken);
            return product;
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken)
        {
            var product = await _productRepository.GetByIdAsync(id, cancellationToken);
            if (product is null)
            {
                throw new EntityNotFoundException(nameof(Product), id);
            }

            await _productRepository.DeleteAsync(product, cancellationToken);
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
