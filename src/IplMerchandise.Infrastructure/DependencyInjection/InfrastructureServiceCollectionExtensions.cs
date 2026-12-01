using Azure.Identity;
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Infrastructure.BackgroundServices;
using IplMerchandise.Infrastructure.CosmosDb;
using IplMerchandise.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;

namespace IplMerchandise.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddCosmosInfrastructure(
        this IServiceCollection services,
        string connectionString,
        string databaseName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        return AddCosmosInfrastructure(
            services,
            () => new CosmosClient(connectionString, CreateCosmosClientOptions()),
            databaseName);
    }

    public static IServiceCollection AddCosmosInfrastructureWithEntraId(
        this IServiceCollection services,
        string accountEndpoint,
        string databaseName,
        string? managedIdentityClientId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountEndpoint);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        return AddCosmosInfrastructure(
            services,
            () => new CosmosClient(
                accountEndpoint,
                new DefaultAzureCredential(new DefaultAzureCredentialOptions
                {
                    ManagedIdentityClientId = managedIdentityClientId
                }),
                CreateCosmosClientOptions()),
            databaseName);
    }

    private static IServiceCollection AddCosmosInfrastructure(
        IServiceCollection services,
        Func<CosmosClient> cosmosClientFactory,
        string databaseName)
    {
        services.AddSingleton(_ => cosmosClientFactory());

        services.AddSingleton<CosmosDbInitializer>(serviceProvider =>
            new CosmosDbInitializer(
                serviceProvider.GetRequiredService<CosmosClient>(),
                databaseName));

        services.AddScoped<StarterCatalogSeeder>();
        services.AddHostedService<CheckoutRecoveryWorker>();

        services.AddScoped<IFranchiseRepository>(serviceProvider =>
           new FranchiseRepository(
               serviceProvider.GetRequiredService<CosmosClient>(),
               databaseName));

        services.AddScoped<IProductRepository>(serviceProvider =>
            new ProductRepository(
                serviceProvider.GetRequiredService<CosmosClient>(),
                databaseName));


        services.AddScoped<IInventoryRepository>(serviceProvider =>
            new InventoryRepository(
                serviceProvider.GetRequiredService<CosmosClient>(),
                databaseName));

        services.AddScoped<ICustomerRepository>(serviceProvider =>
            new CustomerRepository(
                serviceProvider.GetRequiredService<CosmosClient>(),
                databaseName));

        services.AddScoped<ICartRepository>(serviceProvider =>
            new CartRepository(
                serviceProvider.GetRequiredService<CosmosClient>(),
                databaseName));

        services.AddScoped<ICartMutationLock>(serviceProvider =>
            new CosmosCartMutationLock(
                serviceProvider.GetRequiredService<CosmosClient>(),
                databaseName));

        services.AddScoped<IOrderRepository>(serviceProvider =>
            new OrderRepository(serviceProvider.GetRequiredService<CosmosClient>(), databaseName));

        services.AddScoped<IShippingRateRepository>(serviceProvider =>
            new ShippingRateRepository(serviceProvider.GetRequiredService<CosmosClient>(), databaseName));

        services.AddScoped<IIdempotencyRepository>(serviceProvider =>
            new IdempotencyRepository(serviceProvider.GetRequiredService<CosmosClient>(), databaseName));

        services.AddScoped<IInventoryReservationRepository>(serviceProvider =>
            new InventoryReservationRepository(serviceProvider.GetRequiredService<CosmosClient>(), databaseName));

        services.AddScoped<IPriceAuditRepository>(serviceProvider =>
            new PriceAuditRepository(serviceProvider.GetRequiredService<CosmosClient>(), databaseName));

        return services;
    }

    private static CosmosClientOptions CreateCosmosClientOptions() => new()
    {
        ConnectionMode = ConnectionMode.Gateway,
        RequestTimeout = TimeSpan.FromSeconds(10),
        MaxRetryAttemptsOnRateLimitedRequests = 5,
        MaxRetryWaitTimeOnRateLimitedRequests = TimeSpan.FromSeconds(30)
    };
}
