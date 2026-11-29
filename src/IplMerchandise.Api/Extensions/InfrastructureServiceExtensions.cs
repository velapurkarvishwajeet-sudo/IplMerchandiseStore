using IplMerchandise.Infrastructure.DependencyInjection;
using IplMerchandise.Infrastructure.Identity;

namespace IplMerchandise.Api.Extensions;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var cosmosConnectionString = configuration.GetConnectionString("CosmosDb");
        var cosmosDatabaseName = configuration["CosmosDb:DatabaseName"];

        if (string.IsNullOrWhiteSpace(cosmosConnectionString))
        {
            throw new InvalidOperationException(
                "Cosmos DB connection string is not configured.");
        }

        if (string.IsNullOrWhiteSpace(cosmosDatabaseName))
        {
            throw new InvalidOperationException(
                "Cosmos DB database name is not configured.");
        }

        services.AddCosmosInfrastructure(cosmosConnectionString, cosmosDatabaseName);

        var identityConnectionString =
            configuration.GetConnectionString("IdentityDb")
            ?? throw new InvalidOperationException("IdentityDb connection string is missing.");

        services.AddIdentityInfrastructure(identityConnectionString);

        return services;
    }
}
