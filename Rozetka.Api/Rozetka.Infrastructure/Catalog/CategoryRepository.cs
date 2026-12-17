using Microsoft.EntityFrameworkCore;
using Rozetka.Application.Catalog;
using Rozetka.Domain.Entities;
using Rozetka.Infrastructure.Persistence;

namespace Rozetka.Infrastructure.Catalog
{
    public sealed class CategoryRepository : ICategoryRepository
    {
        private readonly ApplicationDbContext _dbContext;

        public CategoryRepository(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken) =>
            await _dbContext.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync(cancellationToken);

        public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
            _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        public Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken) =>
            _dbContext.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Slug == slug, cancellationToken);

        public Task<bool> ExistsBySlugAsync(string slug, int? excludeId, CancellationToken cancellationToken) =>
            _dbContext.Categories.AnyAsync(
                c => c.Slug == slug && (!excludeId.HasValue || c.Id != excludeId.Value),
                cancellationToken);

        public Task<bool> HasProductsAsync(int categoryId, CancellationToken cancellationToken) =>
            _dbContext.Products.AnyAsync(p => p.CategoryId == categoryId, cancellationToken);

        public async Task AddAsync(Category category, CancellationToken cancellationToken)
        {
            _dbContext.Categories.Add(category);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateAsync(Category category, CancellationToken cancellationToken)
        {
            _dbContext.Categories.Update(category);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(Category category, CancellationToken cancellationToken)
        {
            _dbContext.Categories.Remove(category);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
