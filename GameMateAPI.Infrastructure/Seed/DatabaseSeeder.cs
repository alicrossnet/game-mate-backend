using GameMateAPI.Domain.Entities;
using GameMateAPI.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GameMateAPI.Infrastructure.Seed;
public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeeder");

        try
        {
            // 1️ Ensure Roles Exist
            var rolesList = Enum.GetValues(typeof(Roles))
                    .Cast<Roles>()
                    .Select(r => new { RoleId = (int)r,  RoleName = r.ToString()})
                    .ToList();

            foreach (var roleEnum in rolesList)
            {
                if (!await roleManager.RoleExistsAsync(roleEnum.RoleName))
                {
                    var role = new ApplicationRole { Name = roleEnum.RoleName, RoleId = roleEnum.RoleId };
                    var result = await roleManager.CreateAsync(role);
                    if (result.Succeeded)
                    {
                        logger.LogInformation("Created role {Role}", roleEnum.RoleName);
                    }
                    else
                    {
                        logger.LogError("Failed to create role {Role}: {Errors}", roleEnum.RoleName, string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                }
            }

            // 2️ Create Default Super Admin User
            var adminSection = configuration.GetSection("SuperAdminUser");
            var adminEmail = adminSection.GetValue<string>("Email");
            var adminPassword = adminSection.GetValue<string>("Password");

            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            {
                logger.LogWarning("Admin user email or password is not configured. Skipping admin user creation.");
                return;
            }

            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                var user = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FirstName = "Super Admin",
                    LastName = "User",
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(user, adminPassword);
                if (createResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, nameof(Roles.SuperAdmin));
                    logger.LogInformation("Created super admin user: {Email}", adminEmail);
                }
                else
                {
                    logger.LogError("Failed to create admin user: {Errors}", string.Join(", ", createResult.Errors.Select(e => e.Description)));
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to create admin user while seeding");
        }
    }
}
