using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Rozetka.Application.Account;
using Rozetka.Application.Account.Models;

namespace Rozetka.Infrastructure.Identity
{
    /// <summary>
    /// <see cref="IUserAccountStore"/> on top of ASP.NET Core Identity.
    /// UserManager has no CancellationToken overloads, so the token is only checked before each call.
    /// </summary>
    internal sealed class UserAccountStore : IUserAccountStore
    {
        private const string InvalidTokenCode = "InvalidToken";

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public UserAccountStore(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public async Task<UserAccount?> FindByIdAsync(int userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var user = await _userManager.FindByIdAsync(userId.ToString());
            return user is null ? null : ToAccount(user);
        }

        public async Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var user = await _userManager.FindByEmailAsync(email);
            return user is null ? null : ToAccount(user);
        }

        public async Task<UserAccount?> FindByExternalLoginAsync(string provider, string providerKey, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var user = await _userManager.FindByLoginAsync(provider, providerKey);
            return user is null ? null : ToAccount(user);
        }

        public async Task<PasswordCheckResult> CheckPasswordAsync(int userId, string password, CancellationToken cancellationToken)
        {
            var user = await GetUserAsync(userId, cancellationToken);
            var result = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                return PasswordCheckResult.Success;
            }

            return result.IsLockedOut ? PasswordCheckResult.LockedOut : PasswordCheckResult.InvalidPassword;
        }

        public async Task<CreateUserResult> CreateAsync(NewUserAccount newUser, string? password, string role, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var user = new ApplicationUser
            {
                UserName = newUser.Email,
                Email = newUser.Email,
                EmailConfirmed = newUser.EmailConfirmed,
                FirstName = newUser.FirstName,
                LastName = newUser.LastName,
                PhoneNumber = newUser.PhoneNumber,
                AvatarUrl = NullIfTooLong(newUser.AvatarUrl, ApplicationUser.AvatarUrlMaxLength),
                CreatedAtUtc = DateTime.UtcNow
            };

            var created = password is null
                ? await _userManager.CreateAsync(user)
                : await _userManager.CreateAsync(user, password);

            if (!created.Succeeded)
            {
                return new CreateUserResult(null, Descriptions(created));
            }

            var roleAdded = await _userManager.AddToRoleAsync(user, role);
            if (!roleAdded.Succeeded)
            {
                // Do not leave an account without a role behind.
                await _userManager.DeleteAsync(user);
                return new CreateUserResult(null, Descriptions(roleAdded));
            }

            return new CreateUserResult(ToAccount(user), Array.Empty<string>());
        }

        public async Task EnsureExternalLoginAsync(int userId, string provider, string providerKey, CancellationToken cancellationToken)
        {
            var user = await GetUserAsync(userId, cancellationToken);
            var logins = await _userManager.GetLoginsAsync(user);
            if (logins.Any(l => l.LoginProvider == provider && l.ProviderKey == providerKey))
            {
                return;
            }

            var result = await _userManager.AddLoginAsync(user, new UserLoginInfo(provider, providerKey, provider));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to link {provider} login to user {userId}: {string.Join("; ", Descriptions(result))}");
            }
        }

        public async Task<IReadOnlyList<string>> GetRolesAsync(int userId, CancellationToken cancellationToken)
        {
            var user = await GetUserAsync(userId, cancellationToken);
            var roles = await _userManager.GetRolesAsync(user);
            return roles.ToList();
        }

        public async Task<string> GeneratePasswordResetTokenAsync(int userId, CancellationToken cancellationToken)
        {
            var user = await GetUserAsync(userId, cancellationToken);
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            // The raw token contains '+', '/' and '='; Base64Url makes it safe in a link.
            return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        }

        public async Task<AccountOperationResult> ResetPasswordAsync(int userId, string token, string newPassword, CancellationToken cancellationToken)
        {
            var user = await GetUserAsync(userId, cancellationToken);

            string decodedToken;
            try
            {
                decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            }
            catch (FormatException)
            {
                return AccountOperationResult.Failure(Array.Empty<string>(), isInvalidToken: true);
            }

            var result = await _userManager.ResetPasswordAsync(user, decodedToken, newPassword);
            if (result.Succeeded)
            {
                // A successful reset also ends a lockout caused by failed attempts.
                await _userManager.SetLockoutEndDateAsync(user, null);
                await _userManager.ResetAccessFailedCountAsync(user);
                return AccountOperationResult.Success;
            }

            return AccountOperationResult.Failure(
                Descriptions(result),
                result.Errors.Any(e => e.Code == InvalidTokenCode));
        }

        public async Task<AccountOperationResult> UpdateProfileAsync(int userId, UpdateProfileCommand command, CancellationToken cancellationToken)
        {
            var user = await GetUserAsync(userId, cancellationToken);
            user.FirstName = command.FirstName;
            user.LastName = command.LastName;
            user.PhoneNumber = command.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);
            return result.Succeeded
                ? AccountOperationResult.Success
                : AccountOperationResult.Failure(Descriptions(result));
        }

        private async Task<ApplicationUser> GetUserAsync(int userId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return await _userManager.FindByIdAsync(userId.ToString())
                ?? throw new InvalidOperationException($"User {userId} does not exist.");
        }

        private static UserAccount ToAccount(ApplicationUser user) =>
            new(
                user.Id,
                // Every account is created with an email (RequireUniqueEmail); Identity just types it as nullable.
                user.Email ?? string.Empty,
                user.FirstName,
                user.LastName,
                user.PhoneNumber,
                user.AvatarUrl,
                user.IsBlocked,
                user.EmailConfirmed,
                user.CreatedAtUtc);

        private static IReadOnlyList<string> Descriptions(IdentityResult result) =>
            result.Errors.Select(e => e.Description).ToList();

        private static string? NullIfTooLong(string? value, int maxLength) =>
            value is null || value.Length <= maxLength ? value : null;
    }
}
