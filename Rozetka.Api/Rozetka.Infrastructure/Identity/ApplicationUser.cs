using Microsoft.AspNetCore.Identity;

namespace Rozetka.Infrastructure.Identity
{
    public class ApplicationUser : IdentityUser<int>
    {
        /// <summary>Set by an admin; blocked users cannot sign in.</summary>
        public bool IsBlocked { get; set; }
    }
}
