
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IplMerchandise.Infrastructure.Identity;

/// <summary>
/// Provides SQL Server persistence for application identity data.
/// </summary>
/// <remarks>
/// Initializes the identity database context.
/// </remarks>
public sealed class IdentityDbContext(
    DbContextOptions<IdentityDbContext> options)
        : IdentityDbContext<ApplicationUser>(options)
{
}
