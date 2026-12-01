using IplMerchandise.Infrastructure.DependencyInjection;
using IplMerchandise.Infrastructure.Identity;

namespace IplMerchandise.Api.Extensions;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var cosmosAccountEndpoint = configuration["CosmosDb:AccountEndpoint"];
        var cosmosDatabaseName = configuration["CosmosDb:DatabaseName"];

        if (string.IsNullOrWhiteSpace(cosmosDatabaseName))
        {
            throw new InvalidOperationException(
                "Cosmos DB database name is not configured.");
        }

        if (!string.IsNullOrWhiteSpace(cosmosAccountEndpoint))
        {
            services.AddCosmosInfrastructureWithEntraId(
                cosmosAccountEndpoint,
                cosmosDatabaseName,
                configuration["CosmosDb:ManagedIdentityClientId"]);
        }
        else
        {
            var cosmosConnectionString = configuration.GetConnectionString("CosmosDb");
            if (string.IsNullOrWhiteSpace(cosmosConnectionString))
            {
                throw new InvalidOperationException(
                    "Configure CosmosDb:AccountEndpoint for Entra ID authentication or ConnectionStrings:CosmosDb for local development.");
            }

            services.AddCosmosInfrastructure(cosmosConnectionString, cosmosDatabaseName);
        }

        var identityConnectionString =
            configuration.GetConnectionString("IdentityDb")
            ?? throw new InvalidOperationException("IdentityDb connection string is missing.");

        services.AddIdentityInfrastructure(identityConnectionString);

        return services;
    }
}
