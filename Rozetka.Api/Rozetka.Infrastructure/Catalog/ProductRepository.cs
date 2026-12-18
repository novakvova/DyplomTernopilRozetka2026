using Microsoft.EntityFrameworkCore;
using Rozetka.Application.Catalog;
using Rozetka.Application.Catalog.Models;
using Rozetka.Domain.Entities;
using Rozetka.Infrastructure.Persistence;

namespace Rozetka.Infrastructure.Catalog
{
    public sealed class ProductRepository : IProductRepository
    {
        private readonly ApplicationDbContext _dbContext;

        public ProductRepository(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchAsync(
            ProductQuery query,
            CancellationToken cancellationToken)
        {
            IQueryable<Product> products = _dbContext.Products
                .AsNoTracking()
                .Include(p => p.Category);

            if (!query.IncludeInactive)
            {
                products = products.Where(p => p.IsActive);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.ToLowerInvariant();
                products = products.Where(p =>
                    p.Name.ToLower().Contains(term) ||
                    (p.Description != null && p.Description.ToLower().Contains(term)));
            }

            if (query.CategoryId.HasValue)
            {
                products = products.Where(p => p.CategoryId == query.CategoryId.Value);
            }

            if (query.MinPrice.HasValue)
            {
                products = products.Where(p => p.Price >= query.MinPrice.Value);
            }

            if (query.MaxPrice.HasValue)
            {
                products = products.Where(p => p.Price <= query.MaxPrice.Value);
            }

            if (query.InStockOnly == true)
            {
                products = products.Where(p => p.StockQuantity > 0);
            }

            var totalCount = await products.CountAsync(cancellationToken);

            products = query.SortBy switch
            {
                ProductSortBy.PriceAsc => products.OrderBy(p => p.Price).ThenBy(p => p.Id),
                ProductSortBy.PriceDesc => products.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
                ProductSortBy.NameAsc => products.OrderBy(p => p.Name).ThenBy(p => p.Id),
                ProductSortBy.NameDesc => products.OrderByDescending(p => p.Name).ThenBy(p => p.Id),
                _ => products.OrderByDescending(p => p.CreatedAtUtc).ThenByDescending(p => p.Id)
            };

            var skip = (query.Page - 1) * query.PageSize;
            var items = await products
                .Skip(skip)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }

        public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
            _dbContext.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        public Task<Product?> GetBySlugAsync(string slug, CancellationToken cancellationToken) =>
            _dbContext.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken);

        public Task<bool> ExistsBySlugAsync(string slug, int? excludeId, CancellationToken cancellationToken) =>
            _dbContext.Products.AnyAsync(
                p => p.Slug == slug && (!excludeId.HasValue || p.Id != excludeId.Value),
                cancellationToken);

        public async Task AddAsync(Product product, CancellationToken cancellationToken)
        {
            _dbContext.Products.Add(product);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateAsync(Product product, CancellationToken cancellationToken)
        {
            _dbContext.Products.Update(product);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(Product product, CancellationToken cancellationToken)
        {
            _dbContext.Products.Remove(product);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
