using Rozetka.Application.Account.Models;

namespace Rozetka.Application.Account
{
    /// <summary>
    /// Port to the user/identity store (implemented with ASP.NET Core Identity in Infrastructure).
    /// </summary>
    public interface IUserAccountStore
    {
        Task<UserAccount?> FindByIdAsync(int userId, CancellationToken cancellationToken);

        Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);

        Task<UserAccount?> FindByExternalLoginAsync(string provider, string providerKey, CancellationToken cancellationToken);

        /// <summary>Checks the password and counts failed attempts towards lockout.</summary>
        Task<PasswordCheckResult> CheckPasswordAsync(int userId, string password, CancellationToken cancellationToken);

        /// <summary>Creates the account (without a password when <paramref name="password"/> is null) and adds it to the role.</summary>
        Task<CreateUserResult> CreateAsync(NewUserAccount user, string? password, string role, CancellationToken cancellationToken);

        /// <summary>Links an external login to the account if it is not linked yet.</summary>
        Task EnsureExternalLoginAsync(int userId, string provider, string providerKey, CancellationToken cancellationToken);

        Task<IReadOnlyList<string>> GetRolesAsync(int userId, CancellationToken cancellationToken);

        /// <summary>Returns a URL-safe password reset token.</summary>
        Task<string> GeneratePasswordResetTokenAsync(int userId, CancellationToken cancellationToken);

        /// <summary>Resets the password with a token from <see cref="GeneratePasswordResetTokenAsync"/>.</summary>
        Task<AccountOperationResult> ResetPasswordAsync(int userId, string token, string newPassword, CancellationToken cancellationToken);

        Task<AccountOperationResult> UpdateProfileAsync(int userId, UpdateProfileCommand command, CancellationToken cancellationToken);
    }
}
