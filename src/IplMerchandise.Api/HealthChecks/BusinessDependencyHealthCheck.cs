using IplMerchandise.Infrastructure.Identity;
using Microsoft.Azure.Cosmos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace IplMerchandise.Api.HealthChecks;

public sealed class BusinessDependencyHealthCheck(
    CosmosClient cosmosClient,
    IdentityDbContext identityDbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            await cosmosClient.ReadAccountAsync();
            if (!await identityDbContext.Database.CanConnectAsync(cancellationToken))
                return HealthCheckResult.Unhealthy("Identity database is unavailable.");
            return HealthCheckResult.Healthy();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return HealthCheckResult.Unhealthy("A configured business-data dependency is unavailable.");
        }
    }
}
