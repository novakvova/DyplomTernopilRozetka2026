using Rozetka.Application.Account.Models;
using Rozetka.Application.Common;
using Rozetka.Domain.Exceptions;
using Rozetka.Domain.Security;

namespace Rozetka.Application.Account
{
    public sealed class AccountService : IAccountService
    {
        public const string GoogleProvider = "Google";

        private const string InvalidCredentialsMessage = "Невірний email або пароль.";
        private const string LockedOutMessage = "Забагато невдалих спроб входу. Спробуйте пізніше.";
        private const string GoogleFailedMessage = "Не вдалося увійти через Google.";
        private const string InvalidResetLinkMessage = "Посилання для відновлення пароля недійсне або застаріле.";

        private readonly IUserAccountStore _store;
        private readonly IAccessTokenGenerator _tokenGenerator;
        private readonly IGoogleAuthProvider _googleAuthProvider;
        private readonly IAccountEmailSender _emailSender;

        public AccountService(
            IUserAccountStore store,
            IAccessTokenGenerator tokenGenerator,
            IGoogleAuthProvider googleAuthProvider,
            IAccountEmailSender emailSender)
        {
            _store = store;
            _tokenGenerator = tokenGenerator;
            _googleAuthProvider = googleAuthProvider;
            _emailSender = emailSender;
        }

        public async Task<AccessToken> LoginAsync(LoginCommand command, CancellationToken cancellationToken)
        {
            var user = await _store.FindByEmailAsync(NormalizeEmail(command.Email), cancellationToken)
                ?? throw new AuthenticationFailedException(InvalidCredentialsMessage);

            var check = await _store.CheckPasswordAsync(user.Id, command.Password, cancellationToken);
            switch (check)
            {
                case PasswordCheckResult.LockedOut:
                    throw new AuthenticationFailedException(LockedOutMessage);
                case PasswordCheckResult.InvalidPassword:
                    throw new AuthenticationFailedException(InvalidCredentialsMessage);
            }

            // Checked after the password, so a blocked status is shown only to someone who knows it.
            if (user.IsBlocked)
            {
                throw new AccountBlockedException();
            }

            return await IssueTokenAsync(user, cancellationToken);
        }

        public async Task<AccessToken> RegisterAsync(RegisterCommand command, CancellationToken cancellationToken)
        {
            var email = NormalizeEmail(command.Email);
            if (await _store.FindByEmailAsync(email, cancellationToken) is not null)
            {
                throw new DuplicateEntityException("Користувач з таким email уже зареєстрований.");
            }

            var newUser = new NewUserAccount(
                email,
                command.FirstName.Trim(),
                command.LastName.Trim(),
                NormalizeOptional(command.PhoneNumber),
                AvatarUrl: null,
                EmailConfirmed: false);

            var result = await _store.CreateAsync(newUser, command.Password, Roles.Buyer, cancellationToken);
            if (result.User is null)
            {
                throw new DomainValidationException(string.Join(" ", result.Errors));
            }

            return await IssueTokenAsync(result.User, cancellationToken);
        }

        public async Task<AccessToken> LoginWithGoogleAsync(GoogleLoginCommand command, CancellationToken cancellationToken)
        {
            var info = await _googleAuthProvider.GetUserInfoAsync(command.AccessToken, cancellationToken);
            // An unverified Google email must not be linked to an existing account with that email.
            if (info is null || string.IsNullOrWhiteSpace(info.Email) || !info.EmailVerified)
            {
                throw new AuthenticationFailedException(GoogleFailedMessage);
            }

            var user = await _store.FindByExternalLoginAsync(GoogleProvider, info.ProviderKey, cancellationToken)
                ?? await _store.FindByEmailAsync(NormalizeEmail(info.Email), cancellationToken);

            if (user is null)
            {
                var newUser = new NewUserAccount(
                    NormalizeEmail(info.Email),
                    NormalizeOptional(info.FirstName),
                    NormalizeOptional(info.LastName),
                    PhoneNumber: null,
                    NormalizeOptional(info.PictureUrl),
                    EmailConfirmed: true);

                var result = await _store.CreateAsync(newUser, password: null, Roles.Buyer, cancellationToken);
                user = result.User ?? throw new DomainValidationException(string.Join(" ", result.Errors));
            }

            if (user.IsBlocked)
            {
                throw new AccountBlockedException();
            }

            await _store.EnsureExternalLoginAsync(user.Id, GoogleProvider, info.ProviderKey, cancellationToken);
            return await IssueTokenAsync(user, cancellationToken);
        }

        public async Task ForgotPasswordAsync(ForgotPasswordCommand command, CancellationToken cancellationToken)
        {
            var user = await _store.FindByEmailAsync(NormalizeEmail(command.Email), cancellationToken);
            if (user is null || user.IsBlocked)
            {
                // Same answer as for a real account, so the endpoint does not reveal registered emails.
                return;
            }

            var token = await _store.GeneratePasswordResetTokenAsync(user.Id, cancellationToken);
            var sent = await _emailSender.SendPasswordResetAsync(
                new PasswordResetEmail(user.Email, user.FirstName, token),
                cancellationToken);

            if (!sent)
            {
                throw new ExternalServiceException("Не вдалося надіслати лист. Спробуйте пізніше.");
            }
        }

        public async Task ResetPasswordAsync(ResetPasswordCommand command, CancellationToken cancellationToken)
        {
            var user = await _store.FindByEmailAsync(NormalizeEmail(command.Email), cancellationToken)
                ?? throw new DomainValidationException(InvalidResetLinkMessage);

            var result = await _store.ResetPasswordAsync(user.Id, command.Token, command.NewPassword, cancellationToken);
            if (!result.Succeeded)
            {
                throw new DomainValidationException(result.IsInvalidToken
                    ? InvalidResetLinkMessage
                    : string.Join(" ", result.Errors));
            }
        }

        public async Task<UserProfile> GetProfileAsync(int userId, CancellationToken cancellationToken)
        {
            var user = await _store.FindByIdAsync(userId, cancellationToken)
                ?? throw new EntityNotFoundException("User", userId);

            var roles = await _store.GetRolesAsync(user.Id, cancellationToken);
            return new UserProfile(
                user.Id,
                user.Email,
                user.FirstName,
                user.LastName,
                user.PhoneNumber,
                user.AvatarUrl,
                user.EmailConfirmed,
                user.CreatedAtUtc,
                roles);
        }

        public async Task<UserProfile> UpdateProfileAsync(int userId, UpdateProfileCommand command, CancellationToken cancellationToken)
        {
            if (await _store.FindByIdAsync(userId, cancellationToken) is null)
            {
                throw new EntityNotFoundException("User", userId);
            }

            var normalized = new UpdateProfileCommand(
                command.FirstName.Trim(),
                command.LastName.Trim(),
                NormalizeOptional(command.PhoneNumber));

            var result = await _store.UpdateProfileAsync(userId, normalized, cancellationToken);
            if (!result.Succeeded)
            {
                throw new DomainValidationException(string.Join(" ", result.Errors));
            }

            return await GetProfileAsync(userId, cancellationToken);
        }

        private async Task<AccessToken> IssueTokenAsync(UserAccount user, CancellationToken cancellationToken)
        {
            var roles = await _store.GetRolesAsync(user.Id, cancellationToken);
            return _tokenGenerator.Generate(user, roles);
        }

        private static string NormalizeEmail(string email) => email.Trim();

        private static string? NormalizeOptional(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
