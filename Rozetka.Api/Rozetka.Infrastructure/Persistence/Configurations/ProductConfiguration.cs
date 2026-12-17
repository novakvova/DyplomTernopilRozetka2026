using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rozetka.Domain.Entities;

namespace Rozetka.Infrastructure.Persistence.Configurations
{
    public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(Product.NameMaxLength);

            builder.Property(p => p.Slug)
                .IsRequired()
                .HasMaxLength(Product.SlugMaxLength);

            builder.Property(p => p.Description)
                .HasMaxLength(Product.DescriptionMaxLength);

            builder.Property(p => p.Price)
                .IsRequired()
                .HasPrecision(18, 2);

            builder.Property(p => p.StockQuantity)
                .IsRequired();

            builder.Property(p => p.ImageUrl)
                .HasMaxLength(Product.ImageUrlMaxLength);

            builder.Property(p => p.IsActive)
                .IsRequired();

            builder.Property(p => p.CreatedAtUtc)
                .IsRequired();

            builder.Property(p => p.UpdatedAtUtc)
                .IsRequired();

            builder.HasIndex(p => p.Slug)
                .IsUnique();

            builder.HasIndex(p => p.CategoryId);

            builder.HasIndex(p => p.Price);
        }
    }
}
