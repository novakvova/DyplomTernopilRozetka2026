using System.Security.Claims;
using Rozetka.Infrastructure.Authentication;

namespace Rozetka.Api.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>User id from the JWT "id" claim (or NameIdentifier), or null if absent.</summary>
        public static int? GetUserId(this ClaimsPrincipal user)
        {
            var value = user.FindFirst(JwtClaimNames.UserId)?.Value
                ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(value, out var id) ? id : null;
        }
    }
}
