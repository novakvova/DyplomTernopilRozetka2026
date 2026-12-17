using Rozetka.Application.Catalog.Models;
using Rozetka.Domain.Entities;

namespace Rozetka.Application.Catalog
{
    public interface IProductRepository
    {
        Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchAsync(ProductQuery query, CancellationToken cancellationToken);

        Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken);

        Task<Product?> GetBySlugAsync(string slug, CancellationToken cancellationToken);

        Task<bool> ExistsBySlugAsync(string slug, int? excludeId, CancellationToken cancellationToken);

        Task AddAsync(Product product, CancellationToken cancellationToken);

        Task UpdateAsync(Product product, CancellationToken cancellationToken);

        Task DeleteAsync(Product product, CancellationToken cancellationToken);
    }
}
