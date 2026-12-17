using Rozetka.Domain.Entities;

namespace Rozetka.Application.Catalog
{
    public interface ICategoryRepository
    {
        Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken);

        Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken);

        Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken);

        Task<bool> ExistsBySlugAsync(string slug, int? excludeId, CancellationToken cancellationToken);

        Task<bool> HasProductsAsync(int categoryId, CancellationToken cancellationToken);

        Task AddAsync(Category category, CancellationToken cancellationToken);

        Task UpdateAsync(Category category, CancellationToken cancellationToken);

        Task DeleteAsync(Category category, CancellationToken cancellationToken);
    }
}
