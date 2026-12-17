using System.ComponentModel.DataAnnotations;
using Rozetka.Application.Catalog.Models;
using Rozetka.Domain.Entities;

namespace Rozetka.Api.Contracts.Catalog
{
    public sealed record ProductResponse(
        int Id,
        string Name,
        string Slug,
        string? Description,
        decimal Price,
        int StockQuantity,
        bool IsInStock,
        string? ImageUrl,
        bool IsActive,
        int CategoryId,
        string? CategoryName,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc)
    {
        public static ProductResponse From(Product product) =>
            new(
                product.Id,
                product.Name,
                product.Slug,
                product.Description,
                product.Price,
                product.StockQuantity,
                product.IsInStock,
                product.ImageUrl,
                product.IsActive,
                product.CategoryId,
                product.Category?.Name,
                product.CreatedAtUtc,
                product.UpdatedAtUtc);
    }

    public sealed record CreateProductRequest(
        [Required]
        [MaxLength(Product.NameMaxLength)]
        string Name,
        [MaxLength(Product.SlugMaxLength)]
        string? Slug,
        [MaxLength(Product.DescriptionMaxLength)]
        string? Description,
        [Range(0.01, double.MaxValue)]
        decimal Price,
        [Range(0, int.MaxValue)]
        int StockQuantity,
        [MaxLength(Product.ImageUrlMaxLength)]
        string? ImageUrl,
        bool IsActive,
        [Range(1, int.MaxValue)]
        int CategoryId);

    public sealed record UpdateProductRequest(
        [Required]
        [MaxLength(Product.NameMaxLength)]
        string Name,
        [MaxLength(Product.SlugMaxLength)]
        string? Slug,
        [MaxLength(Product.DescriptionMaxLength)]
        string? Description,
        [Range(0.01, double.MaxValue)]
        decimal Price,
        [Range(0, int.MaxValue)]
        int StockQuantity,
        [MaxLength(Product.ImageUrlMaxLength)]
        string? ImageUrl,
        bool IsActive,
        [Range(1, int.MaxValue)]
        int CategoryId);

    public sealed record UpdateProductStockRequest(
        [Range(0, int.MaxValue)]
        int StockQuantity);

    public sealed class ProductListQueryParameters
    {
        /// <summary>Optional case-insensitive search term matched against product name and description.</summary>
        public string? Search { get; init; }

        /// <summary>Filter products by category ID.</summary>
        public int? CategoryId { get; init; }

        /// <summary>Minimum inclusive price filter.</summary>
        public decimal? MinPrice { get; init; }

        /// <summary>Maximum inclusive price filter.</summary>
        public decimal? MaxPrice { get; init; }

        /// <summary>When true, returns only products with StockQuantity &gt; 0.</summary>
        public bool? InStockOnly { get; init; }

        /// <summary>When true (Admin only), includes inactive/hidden products.</summary>
        public bool IncludeInactive { get; init; }

        /// <summary>Sort order for results.</summary>
        public ProductSortBy SortBy { get; init; } = ProductSortBy.Newest;

        /// <summary>1-based page number.</summary>
        public int Page { get; init; } = 1;

        /// <summary>Number of items per page (1-100).</summary>
        public int PageSize { get; init; } = 20;
    }
}
