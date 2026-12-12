using Microsoft.AspNetCore.Hosting;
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

            var context = provider.GetRequiredService<SolarFitContext>();
            if (applyMigrations)
            {
                await context.Database.MigrateAsync();
            }

            await SeedReferenceDataAsync(context);
            await SeedRolesAsync(provider.GetRequiredService<RoleManager<IdentityRole>>());
            var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
            var config = provider.GetRequiredService<IConfiguration>();
            await SeedAdministratorAsync(userManager, config, logger);

            if (provider.GetRequiredService<IWebHostEnvironment>().IsDevelopment() &&
                config.GetValue<bool>("SeedDemo:Enabled"))
            {
                await SeedDemoAccountsAsync(context, userManager, config);
            }
        }

        private static async Task SeedDemoAccountsAsync(
            SolarFitContext context, UserManager<ApplicationUser> userManager, IConfiguration config)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();

            foreach (var (role, email) in new[]
            {
                (AppRoles.Owner, "demo-owner@solarfit.example"),
                (AppRoles.Installer, "demo-installer@solarfit.example")
            })
            {
                var existing = await userManager.FindByEmailAsync(email);
                if (existing != null)
                {
                    var roles = await userManager.GetRolesAsync(existing);
                    if (roles.Count != 1 || roles[0] != role)
                        throw new InvalidOperationException($"The demo address {email} is already used by an account with a different role.");

                    continue;
                }

                var password = config[$"SeedDemo:{role}Password"];
                if (string.IsNullOrWhiteSpace(password))
                    throw new InvalidOperationException($"Set SeedDemo:{role}Password in local user secrets to create {email}.");

                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = $"SolarFit Demo {role}"
                };

                var result = await userManager.CreateAsync(user, password);
                if (result.Succeeded)
                    result = await userManager.AddToRoleAsync(user, role);

                if (!result.Succeeded)
                    throw new InvalidOperationException(
                        $"Could not set up {email}. {string.Join(" ", result.Errors.Select(e => e.Description))}");
            }

            await transaction.CommitAsync();
        }

        // Parameters are added by key, so a parameter introduced later still reaches an existing
        // database. The other lists are seeded only into an empty table, so the administrator's
        // edits are never overwritten.
        private static async Task SeedReferenceDataAsync(SolarFitContext context)
        {
            var existingKeys = await context.SystemParameters.Select(p => p.Key).ToListAsync();
            context.SystemParameters.AddRange(
                SeedData.Parameters().Where(p => !existingKeys.Contains(p.Key)));

            if (!await context.ApplianceReferences.AnyAsync())
            {
                context.ApplianceReferences.AddRange(SeedData.Appliances());
            }

            if (!await context.Components.AnyAsync())
            {
                context.Components.AddRange(SeedData.Components());
            }

            if (!await context.ElectricityRates.AnyAsync())
            {
                context.ElectricityRates.AddRange(SeedData.Rates());
            }

            await context.SaveChangesAsync();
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
