using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rozetka.Application.Account;
using Rozetka.Application.Catalog;
using Rozetka.Application.Weather;
using Rozetka.Infrastructure.Authentication;
using Rozetka.Infrastructure.Catalog;
using Rozetka.Infrastructure.Email;
using Rozetka.Infrastructure.Identity;
using Rozetka.Infrastructure.Persistence;
using Rozetka.Infrastructure.Weather;

namespace Rozetka.Infrastructure
{
    public static class DependencyInjection
    {
        public const string ConnectionStringName = "RozetkaConnection";

        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<IWeatherForecastProvider, RandomWeatherForecastProvider>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IProductRepository, ProductRepository>();

            var connectionString = configuration.GetConnectionString(ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Connection string '{ConnectionStringName}' is not configured. " +
                    $"Set it with: dotnet user-secrets set \"ConnectionStrings:{ConnectionStringName}\" \"<connection string>\" --project Rozetka.Api/Rozetka.Api.csproj");
            }

            services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));

            services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    // Lock the account for a while after repeated wrong passwords.
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                    options.Lockout.AllowedForNewUsers = true;
                })
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            // Password reset links stay valid for 3 hours.
            services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(3));

            // Accounts: identity store, JWT, Google, email.
            services.AddSingleton(TimeProvider.System);
            services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
            services.Configure<GoogleAuthOptions>(configuration.GetSection(GoogleAuthOptions.SectionName));
            services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));
            services.AddScoped<IUserAccountStore, UserAccountStore>();
            services.AddSingleton<IAccessTokenGenerator, JwtAccessTokenGenerator>();
            services.AddHttpClient<IGoogleAuthProvider, GoogleAuthProvider>();
            services.AddScoped<IAccountEmailSender, AccountEmailSender>();

            services.AddHostedService<DbInitializerHostedService>();

            return services;
        }
    }
}
