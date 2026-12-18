using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rozetka.Infrastructure.Identity;

namespace Rozetka.Infrastructure.Persistence.Configurations
{
    public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            builder.Property(u => u.FirstName).HasMaxLength(ApplicationUser.NameMaxLength);
            builder.Property(u => u.LastName).HasMaxLength(ApplicationUser.NameMaxLength);
            builder.Property(u => u.AvatarUrl).HasMaxLength(ApplicationUser.AvatarUrlMaxLength);

            // Existing rows get the migration time; new users set the value in code.
            builder.Property(u => u.CreatedAtUtc).HasDefaultValueSql("now()");
        }
    }
}
