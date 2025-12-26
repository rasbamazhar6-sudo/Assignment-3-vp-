using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagementSystem.Services
{
    /// <summary>
    /// Service to initialize roles and default admin user on application startup
    /// </summary>
    public static class RoleInitializationService
    {
        /// <summary>
        /// Ensures that required roles exist in the system
        /// </summary>
        public static async Task InitializeRolesAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
        {
            const string AdminRole = "Admin";
            const string EmployeeRole = "Employee";

            // Create Admin role if it doesn't exist
            if (!await roleManager.RoleExistsAsync(AdminRole))
            {
                await roleManager.CreateAsync(new IdentityRole(AdminRole));
                logger.LogInformation("✓ Admin role created successfully.");
            }
            else
            {
                logger.LogInformation("✓ Admin role already exists.");
            }

            // Create Employee role if it doesn't exist
            if (!await roleManager.RoleExistsAsync(EmployeeRole))
            {
                await roleManager.CreateAsync(new IdentityRole(EmployeeRole));
                logger.LogInformation("✓ Employee role created successfully.");
            }
            else
            {
                logger.LogInformation("✓ Employee role already exists.");
            }
        }

        /// <summary>
        /// Creates a default admin user if no admin users exist
        /// </summary>
        public static async Task InitializeDefaultAdminAsync(
            UserManager<IdentityUser> userManager,
            IConfiguration configuration,
            ILogger logger)
        {
            var adminEmail = configuration["AdminSettings:Email"] ?? "admin@leavemanagement.com";
            var adminPassword = configuration["AdminSettings:Password"] ?? "Admin@123";

            // Check if any admin users exist
            var adminUsers = await userManager.GetUsersInRoleAsync("Admin");
            if (adminUsers.Any())
            {
                logger.LogInformation("✓ Admin user(s) already exist. Skipping default admin creation.");
                return;
            }

            // Check if the default admin user already exists
            var existingUser = await userManager.FindByEmailAsync(adminEmail);
            if (existingUser != null)
            {
                // User exists but doesn't have Admin role - assign it
                if (!await userManager.IsInRoleAsync(existingUser, "Admin"))
                {
                    await userManager.AddToRoleAsync(existingUser, "Admin");
                    logger.LogInformation("✓ Admin role assigned to existing user: {Email}", adminEmail);
                }
                return;
            }

            // Create new admin user
            var adminUser = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(adminUser, adminPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
                logger.LogInformation("✓ Default admin user created successfully.");
                logger.LogInformation("  Email: {Email}", adminEmail);
                logger.LogInformation("  Password: {Password}", adminPassword);
                logger.LogWarning("⚠ Please change the default admin password after first login!");
            }
            else
            {
                logger.LogError("✗ Failed to create default admin user. Errors: {Errors}",
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
    }
}

