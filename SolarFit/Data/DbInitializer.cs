using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SolarFit.Models;

namespace SolarFit.Data
{
    // Runs once at startup: applies pending migrations (development only), creates the
    // three roles, and creates the administrator account from configuration.
    public static class DbInitializer
    {
        public static async Task InitializeAsync(IServiceProvider services, bool applyMigrations)
        {
            using var scope = services.CreateScope();
            var provider = scope.ServiceProvider;
            var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbInitializer));

            if (applyMigrations)
            {
                await provider.GetRequiredService<SolarFitContext>().Database.MigrateAsync();
            }

            await SeedRolesAsync(provider.GetRequiredService<RoleManager<IdentityRole>>());
            await SeedAdministratorAsync(
                provider.GetRequiredService<UserManager<ApplicationUser>>(),
                provider.GetRequiredService<IConfiguration>(),
                logger);
        }

        private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
        {
            foreach (var role in AppRoles.All)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }

        // The password is read from user-secrets (or an environment variable in deployment)
        // so it never sits in source control.
        private static async Task SeedAdministratorAsync(
            UserManager<ApplicationUser> userManager, IConfiguration config, ILogger logger)
        {
            var email = config["SeedAdmin:Email"];
            var password = config["SeedAdmin:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("SeedAdmin:Email or SeedAdmin:Password is not configured; no administrator account was created.");
                return;
            }

            var admin = await userManager.FindByEmailAsync(email);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = config["SeedAdmin:FullName"] ?? "Administrator"
                };

                var result = await userManager.CreateAsync(admin, password);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Could not create the administrator account: " +
                        string.Join("; ", result.Errors.Select(e => e.Description)));
                }
            }

            if (!await userManager.IsInRoleAsync(admin, AppRoles.Administrator))
            {
                await userManager.AddToRoleAsync(admin, AppRoles.Administrator);
            }
        }
    }
}
