using Microsoft.AspNetCore.Identity;

namespace Rozetka.Infrastructure.Identity
{
    public class ApplicationUser : IdentityUser<int>
    {
        public const int NameMaxLength = 100;
        public const int AvatarUrlMaxLength = 1000;

        /// <summary>Set by an admin; blocked users cannot sign in.</summary>
        public bool IsBlocked { get; set; }

        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        /// <summary>Absolute URL of the avatar (for now the Google picture; S3 later).</summary>
        public string? AvatarUrl { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
