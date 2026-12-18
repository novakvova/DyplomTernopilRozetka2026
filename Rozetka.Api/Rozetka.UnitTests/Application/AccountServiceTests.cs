using Moq;
using Rozetka.Application.Account;
using Rozetka.Application.Account.Models;
using Rozetka.Application.Common;
using Rozetka.Domain.Exceptions;
using Rozetka.Domain.Security;
using Xunit;

namespace Rozetka.UnitTests.Application
{
    public class AccountServiceTests
    {
        private static readonly AccessToken Token = new("jwt", new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        private readonly Mock<IUserAccountStore> _storeMock = new();
        private readonly Mock<IAccessTokenGenerator> _tokenMock = new();
        private readonly Mock<IGoogleAuthProvider> _googleMock = new();
        private readonly Mock<IAccountEmailSender> _emailMock = new();
        private readonly AccountService _sut;

        public AccountServiceTests()
        {
            _tokenMock.Setup(t => t.Generate(It.IsAny<UserAccount>(), It.IsAny<IReadOnlyList<string>>())).Returns(Token);
            _storeMock.Setup(s => s.GetRolesAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { Roles.Buyer });

            _sut = new AccountService(_storeMock.Object, _tokenMock.Object, _googleMock.Object, _emailMock.Object);
        }

        [Fact]
        public async Task LoginAsync_CorrectPassword_ReturnsToken()
        {
            SetupUser(User(1, "a@example.com"));
            _storeMock.Setup(s => s.CheckPasswordAsync(1, "pwd", It.IsAny<CancellationToken>())).ReturnsAsync(PasswordCheckResult.Success);

            var token = await _sut.LoginAsync(new LoginCommand("a@example.com", "pwd"), CancellationToken.None);

            Assert.Equal(Token, token);
        }

        [Fact]
        public async Task LoginAsync_UnknownEmail_ThrowsAuthenticationFailed()
        {
            await Assert.ThrowsAsync<AuthenticationFailedException>(
                () => _sut.LoginAsync(new LoginCommand("nobody@example.com", "pwd"), CancellationToken.None));
        }

        [Fact]
        public async Task LoginAsync_WrongPassword_ThrowsAuthenticationFailed()
        {
            SetupUser(User(1, "a@example.com"));
            _storeMock.Setup(s => s.CheckPasswordAsync(1, "bad", It.IsAny<CancellationToken>())).ReturnsAsync(PasswordCheckResult.InvalidPassword);

            await Assert.ThrowsAsync<AuthenticationFailedException>(
                () => _sut.LoginAsync(new LoginCommand("a@example.com", "bad"), CancellationToken.None));
        }

        [Fact]
        public async Task LoginAsync_LockedOut_ThrowsAuthenticationFailedWithLockoutMessage()
        {
            SetupUser(User(1, "a@example.com"));
            _storeMock.Setup(s => s.CheckPasswordAsync(1, "pwd", It.IsAny<CancellationToken>())).ReturnsAsync(PasswordCheckResult.LockedOut);

            var ex = await Assert.ThrowsAsync<AuthenticationFailedException>(
                () => _sut.LoginAsync(new LoginCommand("a@example.com", "pwd"), CancellationToken.None));

            Assert.Contains("Забагато", ex.Message);
        }

        [Fact]
        public async Task LoginAsync_BlockedUser_ThrowsAccountBlocked()
        {
            SetupUser(User(1, "a@example.com", isBlocked: true));
            _storeMock.Setup(s => s.CheckPasswordAsync(1, "pwd", It.IsAny<CancellationToken>())).ReturnsAsync(PasswordCheckResult.Success);

            await Assert.ThrowsAsync<AccountBlockedException>(
                () => _sut.LoginAsync(new LoginCommand("a@example.com", "pwd"), CancellationToken.None));
            _tokenMock.Verify(t => t.Generate(It.IsAny<UserAccount>(), It.IsAny<IReadOnlyList<string>>()), Times.Never);
        }

        [Fact]
        public async Task RegisterAsync_NewEmail_CreatesBuyerAndReturnsToken()
        {
            var created = User(5, "new@example.com");
            _storeMock
                .Setup(s => s.CreateAsync(It.Is<NewUserAccount>(u => u.Email == "new@example.com" && u.FirstName == "Іван"), "Secret#123", Roles.Buyer, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CreateUserResult(created, Array.Empty<string>()));

            var token = await _sut.RegisterAsync(
                new RegisterCommand(" new@example.com ", "Secret#123", " Іван ", "Франко", null),
                CancellationToken.None);

            Assert.Equal(Token, token);
        }

        [Fact]
        public async Task RegisterAsync_ExistingEmail_ThrowsDuplicateEntity()
        {
            SetupUser(User(1, "taken@example.com"));

            await Assert.ThrowsAsync<DuplicateEntityException>(
                () => _sut.RegisterAsync(new RegisterCommand("taken@example.com", "Secret#123", "A", "B", null), CancellationToken.None));
        }

        [Fact]
        public async Task RegisterAsync_StoreRejectsUser_ThrowsDomainValidation()
        {
            _storeMock
                .Setup(s => s.CreateAsync(It.IsAny<NewUserAccount>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CreateUserResult(null, new[] { "Password too weak." }));

            var ex = await Assert.ThrowsAsync<DomainValidationException>(
                () => _sut.RegisterAsync(new RegisterCommand("x@example.com", "weak", "A", "B", null), CancellationToken.None));

            Assert.Contains("Password too weak.", ex.Message);
        }

        [Fact]
        public async Task LoginWithGoogleAsync_RejectedToken_ThrowsAuthenticationFailed()
        {
            await Assert.ThrowsAsync<AuthenticationFailedException>(
                () => _sut.LoginWithGoogleAsync(new GoogleLoginCommand("bad"), CancellationToken.None));
        }

        [Fact]
        public async Task LoginWithGoogleAsync_UnverifiedEmail_ThrowsAuthenticationFailed()
        {
            _googleMock.Setup(g => g.GetUserInfoAsync("t", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ExternalUserInfo("g1", "a@example.com", false, "A", "B", null));
            SetupUser(User(1, "a@example.com"));

            await Assert.ThrowsAsync<AuthenticationFailedException>(
                () => _sut.LoginWithGoogleAsync(new GoogleLoginCommand("t"), CancellationToken.None));
            _storeMock.Verify(s => s.EnsureExternalLoginAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task LoginWithGoogleAsync_ExistingEmail_LinksGoogleLogin()
        {
            _googleMock.Setup(g => g.GetUserInfoAsync("t", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ExternalUserInfo("g1", "a@example.com", true, "A", "B", null));
            SetupUser(User(1, "a@example.com"));

            var token = await _sut.LoginWithGoogleAsync(new GoogleLoginCommand("t"), CancellationToken.None);

            Assert.Equal(Token, token);
            _storeMock.Verify(s => s.EnsureExternalLoginAsync(1, AccountService.GoogleProvider, "g1", It.IsAny<CancellationToken>()), Times.Once);
            _storeMock.Verify(s => s.CreateAsync(It.IsAny<NewUserAccount>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task LoginWithGoogleAsync_NewUser_CreatesConfirmedBuyerWithoutPassword()
        {
            _googleMock.Setup(g => g.GetUserInfoAsync("t", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ExternalUserInfo("g1", "new@gmail.com", true, "A", "B", "https://example.com/a.jpg"));
            _storeMock
                .Setup(s => s.CreateAsync(It.Is<NewUserAccount>(u => u.EmailConfirmed && u.AvatarUrl == "https://example.com/a.jpg"), null, Roles.Buyer, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CreateUserResult(User(9, "new@gmail.com"), Array.Empty<string>()));

            var token = await _sut.LoginWithGoogleAsync(new GoogleLoginCommand("t"), CancellationToken.None);

            Assert.Equal(Token, token);
            _storeMock.Verify(s => s.EnsureExternalLoginAsync(9, AccountService.GoogleProvider, "g1", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task LoginWithGoogleAsync_BlockedUser_ThrowsAccountBlocked()
        {
            _googleMock.Setup(g => g.GetUserInfoAsync("t", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ExternalUserInfo("g1", "a@example.com", true, "A", "B", null));
            SetupUser(User(1, "a@example.com", isBlocked: true));

            await Assert.ThrowsAsync<AccountBlockedException>(
                () => _sut.LoginWithGoogleAsync(new GoogleLoginCommand("t"), CancellationToken.None));
        }

        [Fact]
        public async Task ForgotPasswordAsync_UnknownEmail_DoesNotSendEmail()
        {
            await _sut.ForgotPasswordAsync(new ForgotPasswordCommand("nobody@example.com"), CancellationToken.None);

            _emailMock.Verify(e => e.SendPasswordResetAsync(It.IsAny<PasswordResetEmail>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ForgotPasswordAsync_KnownEmail_SendsToken()
        {
            SetupUser(User(1, "a@example.com"));
            _storeMock.Setup(s => s.GeneratePasswordResetTokenAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync("reset-token");
            _emailMock.Setup(e => e.SendPasswordResetAsync(It.IsAny<PasswordResetEmail>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

            await _sut.ForgotPasswordAsync(new ForgotPasswordCommand("a@example.com"), CancellationToken.None);

            _emailMock.Verify(e => e.SendPasswordResetAsync(
                It.Is<PasswordResetEmail>(m => m.Email == "a@example.com" && m.Token == "reset-token"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ForgotPasswordAsync_EmailNotSent_ThrowsExternalService()
        {
            SetupUser(User(1, "a@example.com"));
            _storeMock.Setup(s => s.GeneratePasswordResetTokenAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync("reset-token");
            _emailMock.Setup(e => e.SendPasswordResetAsync(It.IsAny<PasswordResetEmail>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

            await Assert.ThrowsAsync<ExternalServiceException>(
                () => _sut.ForgotPasswordAsync(new ForgotPasswordCommand("a@example.com"), CancellationToken.None));
        }

        [Fact]
        public async Task ResetPasswordAsync_InvalidToken_ThrowsDomainValidationWithLinkMessage()
        {
            SetupUser(User(1, "a@example.com"));
            _storeMock.Setup(s => s.ResetPasswordAsync(1, "bad", "New#1234", It.IsAny<CancellationToken>()))
                .ReturnsAsync(AccountOperationResult.Failure(new[] { "Invalid token." }, isInvalidToken: true));

            var ex = await Assert.ThrowsAsync<DomainValidationException>(
                () => _sut.ResetPasswordAsync(new ResetPasswordCommand("a@example.com", "bad", "New#1234"), CancellationToken.None));

            Assert.Contains("недійсне", ex.Message);
        }

        [Fact]
        public async Task GetProfileAsync_UnknownUser_ThrowsEntityNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => _sut.GetProfileAsync(42, CancellationToken.None));
        }

        [Fact]
        public async Task UpdateProfileAsync_ValidCommand_TrimsAndSaves()
        {
            var user = User(1, "a@example.com");
            _storeMock.Setup(s => s.FindByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(user);
            _storeMock.Setup(s => s.UpdateProfileAsync(1, It.IsAny<UpdateProfileCommand>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(AccountOperationResult.Success);

            await _sut.UpdateProfileAsync(1, new UpdateProfileCommand(" Ірина ", " Коваль ", "  "), CancellationToken.None);

            _storeMock.Verify(s => s.UpdateProfileAsync(1, new UpdateProfileCommand("Ірина", "Коваль", null), It.IsAny<CancellationToken>()), Times.Once);
        }

        private void SetupUser(UserAccount user) =>
            _storeMock.Setup(s => s.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        private static UserAccount User(int id, string email, bool isBlocked = false) =>
            new(id, email, "First", "Last", null, null, isBlocked, true, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }
}
