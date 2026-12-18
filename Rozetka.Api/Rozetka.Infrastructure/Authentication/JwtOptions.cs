namespace Rozetka.Infrastructure.Authentication
{
    /// <summary>
    /// JWT settings from the "Jwt" section. <see cref="Key"/> is a secret: user-secrets locally,
    /// an environment variable (Jwt__Key) in deployment, never appsettings.
    /// </summary>
    public sealed class JwtOptions
    {
        public const string SectionName = "Jwt";

        /// <summary>HMAC-SHA256 needs at least 32 bytes of key.</summary>
        public const int MinKeyBytes = 32;

        public string Key { get; set; } = string.Empty;

        public string Issuer { get; set; } = "Rozetka.Api";

        public string Audience { get; set; } = "Rozetka.Client";

        public int AccessTokenLifetimeMinutes { get; set; } = 60 * 24 * 7;
    }
}
