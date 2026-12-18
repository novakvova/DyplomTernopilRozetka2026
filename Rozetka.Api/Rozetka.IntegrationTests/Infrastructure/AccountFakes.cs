using System.Collections.Concurrent;
using Rozetka.Application.Account;
using Rozetka.Application.Account.Models;

namespace Rozetka.IntegrationTests.Infrastructure
{
    public sealed class FakeAccountEmailSender : IAccountEmailSender
    {
        private readonly ConcurrentQueue<PasswordResetEmail> _sent = new();

        public IReadOnlyCollection<PasswordResetEmail> Sent => _sent.ToArray();

        public Task<bool> SendPasswordResetAsync(PasswordResetEmail email, CancellationToken cancellationToken)
        {
            _sent.Enqueue(email);
            return Task.FromResult(true);
        }
    }

    public sealed class FakeGoogleAuthProvider : IGoogleAuthProvider
    {
        private readonly ConcurrentDictionary<string, ExternalUserInfo> _users = new();

        /// <summary>Makes <paramref name="accessToken"/> resolve to <paramref name="user"/>.</summary>
        public void Register(string accessToken, ExternalUserInfo user) => _users[accessToken] = user;

        public Task<ExternalUserInfo?> GetUserInfoAsync(string accessToken, CancellationToken cancellationToken) =>
            Task.FromResult(_users.TryGetValue(accessToken, out var user) ? user : null);
    }
}
