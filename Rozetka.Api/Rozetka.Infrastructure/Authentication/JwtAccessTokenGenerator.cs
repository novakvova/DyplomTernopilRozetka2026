using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Rozetka.Application.Account;
using Rozetka.Application.Account.Models;

namespace Rozetka.Infrastructure.Authentication
{
    /// <summary>
    /// Creates the JWT. Claim names are short and stable so the React client can read them:
    /// id, email, name, image, roles (one claim per role).
    /// </summary>
    internal sealed class JwtAccessTokenGenerator : IAccessTokenGenerator
    {
        private readonly JwtOptions _options;
        private readonly TimeProvider _timeProvider;

        public JwtAccessTokenGenerator(IOptions<JwtOptions> options, TimeProvider timeProvider)
        {
            _options = options.Value;
            _timeProvider = timeProvider;
        }

        public AccessToken Generate(UserAccount user, IReadOnlyList<string> roles)
        {
            var claims = new List<Claim>
            {
                new(JwtClaimNames.UserId, user.Id.ToString()),
                new(JwtClaimNames.Email, user.Email),
                new(JwtClaimNames.Name, $"{user.FirstName} {user.LastName}".Trim()),
                new(JwtClaimNames.Image, user.AvatarUrl ?? string.Empty)
            };
            claims.AddRange(roles.Select(role => new Claim(JwtClaimNames.Roles, role)));

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var expires = now.AddMinutes(_options.AccessTokenLifetimeMinutes);

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                IssuedAt = now,
                NotBefore = now,
                Expires = expires,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)),
                    SecurityAlgorithms.HmacSha256)
            };

            var token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new AccessToken(token, expires);
        }
    }
}
