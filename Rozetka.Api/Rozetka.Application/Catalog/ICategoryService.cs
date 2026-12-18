using Rozetka.Application.Catalog.Models;
using Rozetka.Domain.Entities;

namespace Rozetka.Application.Catalog
{
    public interface ICategoryService
    {
        Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken);

        Task<Category> GetByIdAsync(int id, CancellationToken cancellationToken);

        Task<Category> GetBySlugAsync(string slug, CancellationToken cancellationToken);

        Task<Category> CreateAsync(CreateCategoryCommand command, CancellationToken cancellationToken);

        Task<Category> UpdateAsync(int id, UpdateCategoryCommand command, CancellationToken cancellationToken);

        Task DeleteAsync(int id, CancellationToken cancellationToken);
    }
}
