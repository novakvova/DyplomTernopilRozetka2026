namespace Rozetka.Infrastructure.Authentication
{
    /// <summary>Claim names written into the JWT and read back by the API.</summary>
    public static class JwtClaimNames
    {
        public const string UserId = "id";
        public const string Email = "email";
        public const string Name = "name";
        public const string Image = "image";
        public const string Roles = "roles";
    }
}
