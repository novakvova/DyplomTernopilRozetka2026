using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rozetka.Application.Account;
using Rozetka.Domain.Security;
using Rozetka.Infrastructure.Persistence;

namespace Rozetka.IntegrationTests.Infrastructure
{
    public sealed class RozetkaWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = $"RozetkaTestDb_{Guid.NewGuid():N}";

        /// <summary>Captures password reset emails instead of sending them.</summary>
        public FakeAccountEmailSender EmailSender { get; } = new();

        /// <summary>Answers Google token checks without calling Google.</summary>
        public FakeGoogleAuthProvider GoogleAuthProvider { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");

            // Settings the host needs at startup. Real values (user-secrets) take precedence when present;
            // the database is replaced below, so the connection string is never used.
            builder.UseSetting("ConnectionStrings:RozetkaConnection", "Host=localhost;Database=unused;Username=unused;Password=unused");
            builder.UseSetting("Jwt:Key", "integration-tests-only-signing-key-0123456789abcdef");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();

                services.AddDbContext<ApplicationDbContext>(options =>
                {
                    options.UseInMemoryDatabase(_databaseName);
                });

                services.RemoveAll<IAccountEmailSender>();
                services.AddSingleton<IAccountEmailSender>(EmailSender);
                services.RemoveAll<IGoogleAuthProvider>();
                services.AddSingleton<IGoogleAuthProvider>(GoogleAuthProvider);

                services.AddAuthentication(TestAuthHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, options =>
                    {
                        // Requests that carry a real JWT are checked by the real JWT Bearer handler.
                        options.ForwardDefaultSelector = context =>
                            context.Request.Headers.Authorization.Count > 0 ? JwtBearerDefaults.AuthenticationScheme : null;
                    });

                services.PostConfigure<AuthenticationOptions>(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    options.DefaultForbidScheme = TestAuthHandler.SchemeName;
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                });
            });
        }

        public HttpClient CreateAnonymousClient() => CreateClient();

        public HttpClient CreateAdminClient()
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeaderName, Roles.Admin);
            return client;
        }

        public HttpClient CreateBuyerClient()
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeaderName, Roles.Buyer);
            return client;
        }
    }
}
