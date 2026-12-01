using Microsoft.AspNetCore.Identity;

namespace IplMerchandise.Infrastructure.Identity;

/// <summary>
/// Seeds the application roles required for authorization.
/// </summary>
public sealed class IdentityRoleSeeder(
    RoleManager<IdentityRole> roleManager,
    ILogger<IdentityRoleSeeder> logger)
{

    /// <summary>
    /// Creates the required application roles when they do not exist.
    /// </summary>
    public async Task SeedAsync()
    {
        string[] roles = ["Customer", "Admin"];

        foreach (var role in roles)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(
                new IdentityRole(role));

            if (!result.Succeeded)
            {
                logger.LogError(
                    "Identity role seeding failed. FailureCategory: {FailureCategory}; IdentityErrorCount: {IdentityErrorCount}",
                    "RoleCreationRejected",
                    result.Errors.Count());
                throw new InvalidOperationException(
                    $"Unable to create role '{role}': " +
                    string.Join(", ", result.Errors.Select(
                        error => error.Description)));
            }
        }
    }
}
