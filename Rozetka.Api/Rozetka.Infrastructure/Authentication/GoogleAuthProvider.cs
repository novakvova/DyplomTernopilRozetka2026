using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rozetka.Application.Account;
using Rozetka.Application.Account.Models;

namespace Rozetka.Infrastructure.Authentication
{
    /// <summary>Settings from the "Google" section.</summary>
    public sealed class GoogleAuthOptions
    {
        public const string SectionName = "Google";

        /// <summary>
        /// OAuth client id of the React app. When set, the access token must have been issued
        /// to this client, so tokens obtained by other apps cannot be used to sign in here.
        /// </summary>
        public string? ClientId { get; set; }
    }

    /// <summary>
    /// Validates a Google OAuth access token (sent by the React client) and reads the user's profile.
    /// </summary>
    internal sealed class GoogleAuthProvider : IGoogleAuthProvider
    {
        private const string TokenInfoUrl = "https://oauth2.googleapis.com/tokeninfo";
        private const string UserInfoUrl = "https://www.googleapis.com/oauth2/v2/userinfo";

        private readonly HttpClient _httpClient;
        private readonly GoogleAuthOptions _options;
        private readonly ILogger<GoogleAuthProvider> _logger;

        public GoogleAuthProvider(HttpClient httpClient, IOptions<GoogleAuthOptions> options, ILogger<GoogleAuthProvider> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<ExternalUserInfo?> GetUserInfoAsync(string accessToken, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(_options.ClientId) &&
                !await IsIssuedToOurClientAsync(accessToken, cancellationToken))
            {
                return null;
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, UserInfoUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Google rejected the access token: {Status}", response.StatusCode);
                return null;
            }

            var user = await response.Content.ReadFromJsonAsync<GoogleUserInfo>(cancellationToken);
            if (user is null || string.IsNullOrWhiteSpace(user.Id) || string.IsNullOrWhiteSpace(user.Email))
            {
                return null;
            }

            return new ExternalUserInfo(user.Id, user.Email, user.VerifiedEmail, user.GivenName, user.FamilyName, user.Picture);
        }

        private async Task<bool> IsIssuedToOurClientAsync(string accessToken, CancellationToken cancellationToken)
        {
            var url = $"{TokenInfoUrl}?access_token={Uri.EscapeDataString(accessToken)}";
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Google tokeninfo rejected the access token: {Status}", response.StatusCode);
                return false;
            }

            var info = await response.Content.ReadFromJsonAsync<GoogleTokenInfo>(cancellationToken);
            var issuedTo = info?.Audience ?? info?.AuthorizedParty;
            if (!string.Equals(issuedTo, _options.ClientId, StringComparison.Ordinal))
            {
                _logger.LogWarning("Google access token was issued to another client ({Audience})", issuedTo);
                return false;
            }

            return true;
        }

        private sealed class GoogleUserInfo
        {
            [JsonPropertyName("id")]
            public string? Id { get; set; }

            [JsonPropertyName("email")]
            public string? Email { get; set; }

            [JsonPropertyName("verified_email")]
            public bool VerifiedEmail { get; set; }

            [JsonPropertyName("given_name")]
            public string? GivenName { get; set; }

            [JsonPropertyName("family_name")]
            public string? FamilyName { get; set; }

            [JsonPropertyName("picture")]
            public string? Picture { get; set; }
        }

        private sealed class GoogleTokenInfo
        {
            [JsonPropertyName("aud")]
            public string? Audience { get; set; }

            [JsonPropertyName("azp")]
            public string? AuthorizedParty { get; set; }
        }
    }
}
