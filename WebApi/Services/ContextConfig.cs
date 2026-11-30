
using DAL.UserModels;
using Microsoft.AspNetCore.Identity;

namespace WebApi.Services
{
    public class ContextConfig
    {
        private const string SeedAdminEmail = "admin@gmail.com";
        private const string SeedManagerEmail = "manager@gmail.com";
        private const string SeedOperatorEmail = "operator@gmail.com";

        public const string Admin = "Admin";
        public const string Manager = "Manager";
        public const string Operator = "Operator";
        public const string User = "User";

        private static readonly string[] Roles =
        {
            Admin,
            Manager,
            Operator,
            User
        };

        public static async Task SeedDataAsync(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IConfiguration configuration)
        {
            await SeedRolesAsync(roleManager);

            await SeedAdminAsync(userManager, configuration);

            await SeedManagerAsync(userManager, configuration);

            await SeedOperatorAsync(userManager, configuration);
        }

        // Seed Roles
        private static async Task SeedRolesAsync(
            RoleManager<IdentityRole> roleManager)
        {
            foreach (var role in Roles)
            {
                if (await roleManager.RoleExistsAsync(role))
                    continue;

                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create role {role}: " +
                        string.Join(", ",
                            result.Errors.Select(e => e.Description)));
                }
            }
        }

        // Seed Admin
        private static async Task SeedAdminAsync(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration)
        {
            await SeedUserAsync(
                userManager,
                configuration,
                SeedAdminEmail,
                "Admin",
                "Admin",
                "Seed:AdminPassword",
                Admin);
        }

        // Seed Manager
        private static async Task SeedManagerAsync(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration)
        {
            await SeedUserAsync(
                userManager,
                configuration,
                SeedManagerEmail,
                "Manager",
                "Manager",
                "Seed:ManagerPassword",
                Manager);
        }

        // Seed Operator
        private static async Task SeedOperatorAsync(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration)
        {
            await SeedUserAsync(
                userManager,
                configuration,
                SeedOperatorEmail,
                "Operator",
                "Operator",
                "Seed:OperatorPassword",
                Operator);
        }

        // Shared method for creating users and assigning roles
        private static async Task SeedUserAsync(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            string email,
            string firstName,
            string lastName,
            string passwordKey,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                var password = configuration[passwordKey];

                if (string.IsNullOrWhiteSpace(password))
                {
                    throw new InvalidOperationException(
                        $"{passwordKey} is not configured.");
                }

                user = new ApplicationUser
                {
                    Id = Guid.NewGuid().ToString(),
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = firstName,
                    LastName = lastName,
                    Phone = "0000000000"
                };

                var result = await userManager.CreateAsync(user, password);

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create {role}: " +
                        string.Join(", ",
                            result.Errors.Select(e => e.Description)));
                }
            }

            // Ensure user has the required role
            if (!await userManager.IsInRoleAsync(user, role))
            {
                var result = await userManager.AddToRoleAsync(user, role);

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not assign {role} role: " +
                        string.Join(", ",
                            result.Errors.Select(e => e.Description)));
                }
            }
        }
    }
}
