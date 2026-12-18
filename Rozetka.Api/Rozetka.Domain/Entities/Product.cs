using Rozetka.Domain.Exceptions;

namespace Rozetka.Domain.Entities
{
    public class Product
    {
        public const int NameMaxLength = 200;
        public const int SlugMaxLength = 220;
        public const int DescriptionMaxLength = 4000;
        public const int ImageUrlMaxLength = 1000;

        public int Id { get; private set; }

        public string Name { get; private set; } = string.Empty;

        public string Slug { get; private set; } = string.Empty;

        public string? Description { get; private set; }

        public decimal Price { get; private set; }

        public int StockQuantity { get; private set; }

        public string? ImageUrl { get; private set; }

        public bool IsActive { get; private set; }

        public int CategoryId { get; private set; }

        public Category? Category { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        public DateTime UpdatedAtUtc { get; private set; }

        public bool IsInStock => IsActive && StockQuantity > 0;

        private Product()
        {
        }

        public static Product Create(
            string name,
            string slug,
            string? description,
            decimal price,
            int stockQuantity,
            string? imageUrl,
            bool isActive,
            int categoryId,
            DateTime? nowUtc = null)
        {
            var timestamp = nowUtc ?? DateTime.UtcNow;
            var product = new Product
            {
                CreatedAtUtc = timestamp,
                UpdatedAtUtc = timestamp
            };

            product.ApplyDetails(name, slug, description, price, stockQuantity, imageUrl, isActive, categoryId);
            return product;
        }

        public void Update(
            string name,
            string slug,
            string? description,
            decimal price,
            int stockQuantity,
            string? imageUrl,
            bool isActive,
            int categoryId,
            DateTime? nowUtc = null)
        {
            ApplyDetails(name, slug, description, price, stockQuantity, imageUrl, isActive, categoryId);
            UpdatedAtUtc = nowUtc ?? DateTime.UtcNow;
        }

        public void SetStockQuantity(int stockQuantity, DateTime? nowUtc = null)
        {
            if (stockQuantity < 0)
            {
                throw new DomainValidationException("Product stock quantity cannot be negative.");
            }

            StockQuantity = stockQuantity;
            UpdatedAtUtc = nowUtc ?? DateTime.UtcNow;
        }

        public void AdjustStock(int delta, DateTime? nowUtc = null)
        {
            var nextStock = StockQuantity + delta;
            if (nextStock < 0)
            {
                throw new DomainValidationException("Insufficient stock for the requested adjustment.");
            }

            StockQuantity = nextStock;
            UpdatedAtUtc = nowUtc ?? DateTime.UtcNow;
        }

        public void Activate(DateTime? nowUtc = null)
        {
            IsActive = true;
            UpdatedAtUtc = nowUtc ?? DateTime.UtcNow;
        }

        public void Deactivate(DateTime? nowUtc = null)
        {
            IsActive = false;
            UpdatedAtUtc = nowUtc ?? DateTime.UtcNow;
        }

        private void ApplyDetails(
            string name,
            string slug,
            string? description,
            decimal price,
            int stockQuantity,
            string? imageUrl,
            bool isActive,
            int categoryId)
        {
            var trimmedName = name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmedName))
            {
                throw new DomainValidationException("Product name is required.");
            }

            if (trimmedName.Length > NameMaxLength)
            {
                throw new DomainValidationException($"Product name cannot exceed {NameMaxLength} characters.");
            }

            var trimmedSlug = slug?.Trim().ToLowerInvariant() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmedSlug))
            {
                throw new DomainValidationException("Product slug is required.");
            }

            if (trimmedSlug.Length > SlugMaxLength)
            {
                throw new DomainValidationException($"Product slug cannot exceed {SlugMaxLength} characters.");
            }

            var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
            if (trimmedDescription is not null && trimmedDescription.Length > DescriptionMaxLength)
            {
                throw new DomainValidationException($"Product description cannot exceed {DescriptionMaxLength} characters.");
            }

            if (price <= 0)
            {
                throw new DomainValidationException("Product price must be greater than zero.");
            }

            if (stockQuantity < 0)
            {
                throw new DomainValidationException("Product stock quantity cannot be negative.");
            }

            var trimmedImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
            if (trimmedImageUrl is not null)
            {
                if (trimmedImageUrl.Length > ImageUrlMaxLength)
                {
                    throw new DomainValidationException($"Product image URL cannot exceed {ImageUrlMaxLength} characters.");
                }

                if (!Uri.TryCreate(trimmedImageUrl, UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    throw new DomainValidationException("Product image URL must be a valid HTTP or HTTPS URL.");
                }
            }

            if (categoryId <= 0)
            {
                throw new DomainValidationException("A valid category ID is required.");
            }

            Name = trimmedName;
            Slug = trimmedSlug;
            Description = trimmedDescription;
            Price = decimal.Round(price, 2, MidpointRounding.AwayFromZero);
            StockQuantity = stockQuantity;
            ImageUrl = trimmedImageUrl;
            IsActive = isActive;
            CategoryId = categoryId;
        }
    }
}
