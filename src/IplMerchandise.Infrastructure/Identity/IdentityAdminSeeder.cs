using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace IplMerchandise.Infrastructure.Identity;

/// <summary>Creates or assigns the configured bootstrap administrator account.</summary>
public sealed class IdentityAdminSeeder
{
    private const string AdminRole = "Admin";
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<IdentityAdminSeeder> _logger;

    /// <summary>Initializes the bootstrap administrator seeder.</summary>
    public IdentityAdminSeeder(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IConfiguration configuration,
        ILogger<IdentityAdminSeeder> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>Creates the configured administrator if needed without changing an existing password.</summary>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = _configuration["AdminBootstrap:Email"]?.Trim();
        var password = _configuration["AdminBootstrap:Password"];

        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            _logger.LogInformation("Bootstrap administrator is not configured; no administrator account was created.");
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Both AdminBootstrap:Email and AdminBootstrap:Password must be configured to provision the bootstrap administrator.");
        }

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email
            };

            var createResult = await _userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Unable to create the configured bootstrap administrator: " +
                    string.Join(", ", createResult.Errors.Select(error => error.Description)));
            }
        }

        if (!await _roleManager.RoleExistsAsync(AdminRole))
        {
            throw new InvalidOperationException("The Admin role must be seeded before the bootstrap administrator.");
        }

        if (await _userManager.IsInRoleAsync(user, AdminRole))
        {
            _logger.LogInformation("Configured bootstrap administrator is already assigned the Admin role.");
            return;
        }

        var roleResult = await _userManager.AddToRoleAsync(user, AdminRole);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Unable to assign the Admin role to the configured bootstrap administrator: " +
                string.Join(", ", roleResult.Errors.Select(error => error.Description)));
        }

        _logger.LogInformation("Configured bootstrap administrator was created or assigned the Admin role.");
    }
}
