namespace Rozetka.Application.Catalog.Models
{
    public sealed record CreateCategoryCommand(
        string Name,
        string? Slug,
        string? Description);

    public sealed record UpdateCategoryCommand(
        string Name,
        string? Slug,
        string? Description);

    public sealed record CreateProductCommand(
        string Name,
        string? Slug,
        string? Description,
        decimal Price,
        int StockQuantity,
        string? ImageUrl,
        bool IsActive,
        int CategoryId);

    public sealed record UpdateProductCommand(
        string Name,
        string? Slug,
        string? Description,
        decimal Price,
        int StockQuantity,
        string? ImageUrl,
        bool IsActive,
        int CategoryId);

    public enum ProductSortBy
    {
        Newest = 0,
        PriceAsc = 1,
        PriceDesc = 2,
        NameAsc = 3,
        NameDesc = 4
    }

    public sealed record ProductQuery(
        string? Search = null,
        int? CategoryId = null,
        decimal? MinPrice = null,
        decimal? MaxPrice = null,
        bool? InStockOnly = null,
        bool IncludeInactive = false,
        ProductSortBy SortBy = ProductSortBy.Newest,
        int Page = 1,
        int PageSize = 20);
}
