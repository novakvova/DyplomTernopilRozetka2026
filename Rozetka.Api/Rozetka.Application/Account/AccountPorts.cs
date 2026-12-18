using Rozetka.Application.Account.Models;

namespace Rozetka.Application.Account
{
    /// <summary>Issues access tokens (JWT) for a signed-in user.</summary>
    public interface IAccessTokenGenerator
    {
        AccessToken Generate(UserAccount user, IReadOnlyList<string> roles);
    }

    /// <summary>Checks a Google access token and returns the Google user, or null if Google rejects it.</summary>
    public interface IGoogleAuthProvider
    {
        Task<ExternalUserInfo?> GetUserInfoAsync(string accessToken, CancellationToken cancellationToken);
    }

    /// <summary>Sends account emails. Returns false when the email could not be sent.</summary>
    public interface IAccountEmailSender
    {
        Task<bool> SendPasswordResetAsync(PasswordResetEmail email, CancellationToken cancellationToken);
    }
}
