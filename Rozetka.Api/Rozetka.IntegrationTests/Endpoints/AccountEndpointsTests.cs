using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Rozetka.Api.Contracts.Account;
using Rozetka.Application.Account.Models;
using Rozetka.Domain.Security;
using Rozetka.Infrastructure.Identity;
using Rozetka.IntegrationTests.Infrastructure;
using Xunit;

namespace Rozetka.IntegrationTests.Endpoints
{
    public class AccountEndpointsTests
    {
        private const string Password = "Secret#123";

        [Fact]
        public async Task Register_ValidRequest_ReturnsTokenThatOpensProfile()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();

            var auth = await RegisterAsync(client, "olena@example.com");

            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/account/profile");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
            var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var profile = await response.Content.ReadFromJsonAsync<ProfileResponse>();
            Assert.NotNull(profile);
            Assert.Equal("olena@example.com", profile.Email);
            Assert.Equal("Олена", profile.FirstName);
            Assert.Equal(new[] { Roles.Buyer }, profile.Roles);
        }

        [Fact]
        public async Task Register_DuplicateEmail_ReturnsConflict()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();
            await RegisterAsync(client, "dup@example.com");

            var response = await client.PostAsJsonAsync("/api/account/register", NewRegisterRequest("dup@example.com"));

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task Register_WeakPassword_ReturnsBadRequest()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();

            var request = NewRegisterRequest("weak@example.com") with { Password = "12345678", ConfirmPassword = "12345678" };
            var response = await client.PostAsJsonAsync("/api/account/register", request);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task Login_CorrectPassword_ReturnsToken()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();
            await RegisterAsync(client, "login@example.com");

            var response = await client.PostAsJsonAsync("/api/account/login", new LoginRequest { Email = "login@example.com", Password = Password });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
            Assert.False(string.IsNullOrWhiteSpace(auth?.Token));
        }

        [Fact]
        public async Task Login_WrongPassword_ReturnsUnauthorized()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();
            await RegisterAsync(client, "wrong@example.com");

            var response = await client.PostAsJsonAsync("/api/account/login", new LoginRequest { Email = "wrong@example.com", Password = "Wrong#123" });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Login_AfterFiveWrongPasswords_LocksAccount()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();
            await RegisterAsync(client, "lock@example.com");

            for (var i = 0; i < 5; i++)
            {
                await client.PostAsJsonAsync("/api/account/login", new LoginRequest { Email = "lock@example.com", Password = "Wrong#123" });
            }

            var response = await client.PostAsJsonAsync("/api/account/login", new LoginRequest { Email = "lock@example.com", Password = Password });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Login_BlockedUser_ReturnsForbidden()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();
            await RegisterAsync(client, "blocked@example.com");
            await BlockUserAsync(factory, "blocked@example.com");

            var response = await client.PostAsJsonAsync("/api/account/login", new LoginRequest { Email = "blocked@example.com", Password = Password });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task ForgotPassword_ThenResetPassword_AllowsLoginWithNewPassword()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();
            await RegisterAsync(client, "reset@example.com");

            var forgot = await client.PostAsJsonAsync("/api/account/forgot-password", new ForgotPasswordRequest { Email = "reset@example.com" });
            Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);
            var email = Assert.Single(factory.EmailSender.Sent);

            const string newPassword = "NewSecret#456";
            var reset = await client.PostAsJsonAsync("/api/account/reset-password", new ResetPasswordRequest
            {
                Email = "reset@example.com",
                Token = email.Token,
                Password = newPassword,
                ConfirmPassword = newPassword
            });
            Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

            var oldLogin = await client.PostAsJsonAsync("/api/account/login", new LoginRequest { Email = "reset@example.com", Password = Password });
            var newLogin = await client.PostAsJsonAsync("/api/account/login", new LoginRequest { Email = "reset@example.com", Password = newPassword });
            Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
            Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
        }

        [Fact]
        public async Task ForgotPassword_UnknownEmail_ReturnsOkWithoutSending()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();

            var response = await client.PostAsJsonAsync("/api/account/forgot-password", new ForgotPasswordRequest { Email = "nobody@example.com" });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Empty(factory.EmailSender.Sent);
        }

        [Fact]
        public async Task ResetPassword_InvalidToken_ReturnsBadRequest()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();
            await RegisterAsync(client, "badtoken@example.com");

            var response = await client.PostAsJsonAsync("/api/account/reset-password", new ResetPasswordRequest
            {
                Email = "badtoken@example.com",
                Token = "not-a-real-token",
                Password = "NewSecret#456",
                ConfirmPassword = "NewSecret#456"
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task GoogleLogin_NewUser_CreatesBuyerAccount()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();
            factory.GoogleAuthProvider.Register("google-token", new ExternalUserInfo(
                "google-id-1", "taras@gmail.com", true, "Тарас", "Шевченко", "https://example.com/taras.jpg"));

            var response = await client.PostAsJsonAsync("/api/account/google-login", new GoogleLoginRequest { Token = "google-token" });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
            var profile = await GetProfileAsync(client, auth!.Token);
            Assert.Equal("taras@gmail.com", profile.Email);
            Assert.Equal("https://example.com/taras.jpg", profile.AvatarUrl);
            Assert.True(profile.EmailConfirmed);
            Assert.Equal(new[] { Roles.Buyer }, profile.Roles);
        }

        [Fact]
        public async Task GoogleLogin_RejectedToken_ReturnsUnauthorized()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();

            var response = await client.PostAsJsonAsync("/api/account/google-login", new GoogleLoginRequest { Token = "unknown" });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetProfile_WithoutToken_ReturnsUnauthorized()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();

            var response = await client.GetAsync("/api/account/profile");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task UpdateProfile_ValidRequest_SavesChanges()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();
            var auth = await RegisterAsync(client, "update@example.com");

            using var request = new HttpRequestMessage(HttpMethod.Put, "/api/account/profile")
            {
                Content = JsonContent.Create(new UpdateProfileRequest { FirstName = "Ірина", LastName = "Коваль", PhoneNumber = "+380501112233" })
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
            var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var profile = await GetProfileAsync(client, auth.Token);
            Assert.Equal("Ірина", profile.FirstName);
            Assert.Equal("Коваль", profile.LastName);
            Assert.Equal("+380501112233", profile.PhoneNumber);
        }

        [Fact]
        public async Task AdminEndpoint_WithBuyerJwt_ReturnsForbidden()
        {
            await using var factory = new RozetkaWebApplicationFactory();
            using var client = factory.CreateAnonymousClient();
            var auth = await RegisterAsync(client, "buyer@example.com");

            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/categories")
            {
                Content = JsonContent.Create(new { name = "Laptops" })
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
            var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        private static RegisterRequest NewRegisterRequest(string email) => new()
        {
            FirstName = "Олена",
            LastName = "Петренко",
            Email = email,
            Password = Password,
            ConfirmPassword = Password
        };

        private static async Task<AuthResponse> RegisterAsync(HttpClient client, string email)
        {
            var response = await client.PostAsJsonAsync("/api/account/register", NewRegisterRequest(email));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
            Assert.NotNull(auth);
            return auth;
        }

        private static async Task<ProfileResponse> GetProfileAsync(HttpClient client, string token)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/account/profile");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var profile = await response.Content.ReadFromJsonAsync<ProfileResponse>();
            Assert.NotNull(profile);
            return profile;
        }

        private static async Task BlockUserAsync(RozetkaWebApplicationFactory factory, string email)
        {
            using var scope = factory.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByEmailAsync(email);
            Assert.NotNull(user);
            user.IsBlocked = true;
            await userManager.UpdateAsync(user);
        }
    }
}
