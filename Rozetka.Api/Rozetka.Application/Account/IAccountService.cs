using Rozetka.Application.Account.Models;

namespace Rozetka.Application.Account
{
    public interface IAccountService
    {
        /// <summary>Signs in with email and password. Blocked and locked-out users are rejected.</summary>
        Task<AccessToken> LoginAsync(LoginCommand command, CancellationToken cancellationToken);

        /// <summary>Registers a buyer and signs them in.</summary>
        Task<AccessToken> RegisterAsync(RegisterCommand command, CancellationToken cancellationToken);

        /// <summary>Signs in with a Google access token; creates a buyer account on first sign-in.</summary>
        Task<AccessToken> LoginWithGoogleAsync(GoogleLoginCommand command, CancellationToken cancellationToken);

        /// <summary>Sends a reset link. Does not reveal whether the email is registered.</summary>
        Task ForgotPasswordAsync(ForgotPasswordCommand command, CancellationToken cancellationToken);

        Task ResetPasswordAsync(ResetPasswordCommand command, CancellationToken cancellationToken);

        Task<UserProfile> GetProfileAsync(int userId, CancellationToken cancellationToken);

        Task<UserProfile> UpdateProfileAsync(int userId, UpdateProfileCommand command, CancellationToken cancellationToken);
    }
}
