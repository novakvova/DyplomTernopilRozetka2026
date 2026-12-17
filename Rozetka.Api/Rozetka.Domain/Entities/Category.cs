using Rozetka.Domain.Exceptions;

namespace Rozetka.Domain.Entities
{
    public class Category
    {
        public const int NameMaxLength = 100;
        public const int SlugMaxLength = 120;
        public const int DescriptionMaxLength = 500;

        public int Id { get; private set; }

        public string Name { get; private set; } = string.Empty;

        public string Slug { get; private set; } = string.Empty;

        public string? Description { get; private set; }

        public DateTime CreatedAtUtc { get; private set; }

        public DateTime UpdatedAtUtc { get; private set; }

        public ICollection<Product> Products { get; private set; } = new List<Product>();

        private Category()
        {
        }

        public static Category Create(string name, string slug, string? description, DateTime? nowUtc = null)
        {
            var timestamp = nowUtc ?? DateTime.UtcNow;
            var category = new Category
            {
                CreatedAtUtc = timestamp,
                UpdatedAtUtc = timestamp
            };

            category.ApplyDetails(name, slug, description);
            return category;
        }

        public void Update(string name, string slug, string? description, DateTime? nowUtc = null)
        {
            ApplyDetails(name, slug, description);
            UpdatedAtUtc = nowUtc ?? DateTime.UtcNow;
        }

        private void ApplyDetails(string name, string slug, string? description)
        {
            var trimmedName = name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmedName))
            {
                throw new DomainValidationException("Category name is required.");
            }

            if (trimmedName.Length > NameMaxLength)
            {
                throw new DomainValidationException($"Category name cannot exceed {NameMaxLength} characters.");
            }

            var trimmedSlug = slug?.Trim().ToLowerInvariant() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmedSlug))
            {
                throw new DomainValidationException("Category slug is required.");
            }

            if (trimmedSlug.Length > SlugMaxLength)
            {
                throw new DomainValidationException($"Category slug cannot exceed {SlugMaxLength} characters.");
            }

            var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
            if (trimmedDescription is not null && trimmedDescription.Length > DescriptionMaxLength)
            {
                throw new DomainValidationException($"Category description cannot exceed {DescriptionMaxLength} characters.");
            }

            Name = trimmedName;
            Slug = trimmedSlug;
            Description = trimmedDescription;
        }
    }
}
