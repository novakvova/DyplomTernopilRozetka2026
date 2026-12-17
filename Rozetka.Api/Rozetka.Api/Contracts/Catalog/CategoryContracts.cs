using System.ComponentModel.DataAnnotations;
using Rozetka.Domain.Entities;

namespace Rozetka.Api.Contracts.Catalog
{
    public sealed record CategoryResponse(
        int Id,
        string Name,
        string Slug,
        string? Description,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc)
    {
        public static CategoryResponse From(Category category) =>
            new(
                category.Id,
                category.Name,
                category.Slug,
                category.Description,
                category.CreatedAtUtc,
                category.UpdatedAtUtc);
    }

    public sealed record CreateCategoryRequest(
        [Required]
        [MaxLength(Category.NameMaxLength)]
        string Name,
        [MaxLength(Category.SlugMaxLength)]
        string? Slug = null,
        [MaxLength(Category.DescriptionMaxLength)]
        string? Description = null);

    public sealed record UpdateCategoryRequest(
        [Required]
        [MaxLength(Category.NameMaxLength)]
        string Name,
        [MaxLength(Category.SlugMaxLength)]
        string? Slug = null,
        [MaxLength(Category.DescriptionMaxLength)]
        string? Description = null);
}
