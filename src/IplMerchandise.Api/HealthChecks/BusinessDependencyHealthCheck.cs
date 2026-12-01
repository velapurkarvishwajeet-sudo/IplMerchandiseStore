using IplMerchandise.Infrastructure.Identity;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace IplMerchandise.Api.HealthChecks;

public sealed class BusinessDependencyHealthCheck(
    CosmosClient cosmosClient,
    IdentityDbContext identityDbContext,
    ILogger<BusinessDependencyHealthCheck> logger) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var dependency = "CosmosDb";
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            await cosmosClient.ReadAccountAsync();
            dependency = "IdentityDb";
            if (!await identityDbContext.Database.CanConnectAsync(cancellationToken))
            {
                logger.LogWarning("Readiness check failed. Dependency: {Dependency}; FailureCategory: {FailureCategory}", dependency, "ConnectionUnavailable");
                return HealthCheckResult.Unhealthy("Identity database is unavailable.");
            }
            return HealthCheckResult.Healthy();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "Readiness check failed. Dependency: {Dependency}; ExceptionType: {ExceptionType}",
                dependency,
                exception.GetType().Name);
            return HealthCheckResult.Unhealthy("A configured business-data dependency is unavailable.");
        }
    }
}
