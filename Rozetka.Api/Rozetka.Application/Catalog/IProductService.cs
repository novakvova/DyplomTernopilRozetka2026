using Rozetka.Application.Catalog.Models;
using Rozetka.Application.Common;
using Rozetka.Domain.Entities;

namespace Rozetka.Application.Catalog
{
    public interface IProductService
    {
        Task<PagedResult<Product>> SearchAsync(ProductQuery query, CancellationToken cancellationToken);

        Task<Product> GetByIdAsync(int id, bool includeInactive, CancellationToken cancellationToken);

        Task<Product> GetBySlugAsync(string slug, bool includeInactive, CancellationToken cancellationToken);

        Task<Product> CreateAsync(CreateProductCommand command, CancellationToken cancellationToken);

        Task<Product> UpdateAsync(int id, UpdateProductCommand command, CancellationToken cancellationToken);

        Task<Product> UpdateStockAsync(int id, int stockQuantity, CancellationToken cancellationToken);

        Task DeleteAsync(int id, CancellationToken cancellationToken);
    }
}
