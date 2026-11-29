
using Microsoft.AspNetCore.Identity;

namespace IplMerchandise.Infrastructure.Identity;

/// <summary>
/// Seeds the application roles required for authorization.
/// </summary>
public sealed class IdentityRoleSeeder
{
    private readonly RoleManager<IdentityRole> _roleManager;

    /// <summary>
    /// Initializes the role seeder.
    /// </summary>
    public IdentityRoleSeeder(RoleManager<IdentityRole> roleManager)
    {
        _roleManager = roleManager;
    }

    /// <summary>
    /// Creates the required application roles when they do not exist.
    /// </summary>
    public async Task SeedAsync()
    {
        string[] roles = ["Customer", "Admin"];

        foreach (var role in roles)
        {
            if (await _roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await _roleManager.CreateAsync(
                new IdentityRole(role));

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Unable to create role '{role}': " +
                    string.Join(", ", result.Errors.Select(
                        error => error.Description)));
            }
        }
    }
}
