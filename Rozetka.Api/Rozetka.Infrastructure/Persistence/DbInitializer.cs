using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Rozetka.Domain.Security;
using Rozetka.Infrastructure.Identity;

namespace Rozetka.Infrastructure.Persistence
{
    /// <summary>
    /// Applies migrations, then seeds roles and the initial admin/buyer accounts.
    /// Account credentials come from configuration (`Seed:Admin:*`, `Seed:Buyer:*`),
    /// never from source code. An account is skipped when its section is not configured.
    /// </summary>
    public static class DbInitializer
    {
        public static async Task InitializeAsync(IServiceProvider services, ILogger logger, CancellationToken cancellationToken)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;

            var db = sp.GetRequiredService<ApplicationDbContext>();
            if (db.Database.IsRelational())
            {
                await db.Database.MigrateAsync(cancellationToken);
            }
            else
            {
                await db.Database.EnsureCreatedAsync(cancellationToken);
            }

            await SeedRolesAsync(sp.GetRequiredService<RoleManager<ApplicationRole>>());

            var configuration = sp.GetRequiredService<IConfiguration>();
            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

            await SeedUserAsync(userManager, configuration.GetSection("Seed:Admin"), Roles.Admin, logger);
            await SeedUserAsync(userManager, configuration.GetSection("Seed:Buyer"), Roles.Buyer, logger);
        }

        private static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager)
        {
            foreach (var role in new[] { Roles.Buyer, Roles.Admin })
            {
                if (await roleManager.RoleExistsAsync(role))
                {
                    continue;
                }

                var result = await roleManager.CreateAsync(new ApplicationRole(role));
                ThrowIfFailed(result, $"create role '{role}'");
            }
        }

        private static async Task SeedUserAsync(UserManager<ApplicationUser> userManager, IConfigurationSection section, string role, ILogger logger)
        {
            var email = section["Email"];
            var password = section["Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("Seed user for role {Role} is not configured ({Section}: Email, Password); skipping.", role, section.Path);
                return;
            }

            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var created = await userManager.CreateAsync(user, password);
                ThrowIfFailed(created, $"create seed user '{email}'");
                logger.LogInformation("Created seed user {Email} in role {Role}.", email, role);
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                var added = await userManager.AddToRoleAsync(user, role);
                ThrowIfFailed(added, $"add seed user '{email}' to role '{role}'");
            }
        }

        private static void ThrowIfFailed(IdentityResult result, string action)
        {
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to {action}: {errors}");
            }
        }
    }
}
