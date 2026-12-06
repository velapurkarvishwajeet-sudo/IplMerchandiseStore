namespace IplMerchandise.Infrastructure.CosmosDb;

/// <summary>Creates and updates the application's Cosmos DB containers and indexes.</summary>
public sealed class CosmosDbInitializer
{
    private readonly CosmosClient _cosmosClient;
    private readonly string _databaseName;
    private readonly ILogger<CosmosDbInitializer> _logger;

    private static readonly ContainerDefinition[] Containers =
    [
        new("Franchises", "/id"),
        new("Products", "/franchiseId", [["/name", "/id"]]),
        new("Inventory", "/franchiseId"),
        new("InventoryAudits", "/franchiseId"),
        new("PriceAudits", "/franchiseId"),
        new("Customers", "/id"),
        new("Carts", "/customerId"),
        new("CartMutationLocks", "/customerId", EnableTimeToLive: true),
        new("Orders", "/customerId", [["/createdAtUtc", "/id"]]),
        new("ShippingRates", "/stateCode"),
        new("IdempotencyRecords", "/customerId", EnableTimeToLive: true)
    ];

    /// <summary>Initializes the Cosmos DB schema initializer.</summary>
    public CosmosDbInitializer(
        CosmosClient cosmosClient,
        string databaseName,
        ILogger<CosmosDbInitializer> logger)
    {
        ArgumentNullException.ThrowIfNull(cosmosClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        _cosmosClient = cosmosClient;
        _databaseName = databaseName;
        _logger = logger;
    }

    /// <summary>Creates configured containers and applies required schema updates.</summary>
    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        var databaseResponse =
            await _cosmosClient.CreateDatabaseIfNotExistsAsync(
                _databaseName,
                cancellationToken: cancellationToken);

        var database = databaseResponse.Database;
        var databaseCreated = databaseResponse.StatusCode == System.Net.HttpStatusCode.Created;
        var containersCreated = 0;
        var containersUpdated = 0;

        foreach (var definition in Containers)
        {
            var containerProperties = new ContainerProperties(
                definition.Name,
                definition.PartitionKeyPath);
            AddCompositeIndexes(containerProperties.IndexingPolicy, definition.CompositeIndexes);

            var response = await database.CreateContainerIfNotExistsAsync(
                containerProperties,
                cancellationToken: cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.Created)
                containersCreated++;

            if (definition.CompositeIndexes is null && !definition.EnableTimeToLive)
                continue;

            var existingResponse = await response.Container.ReadContainerAsync(cancellationToken: cancellationToken);
            var existingProperties = existingResponse.Resource;
            var needsUpdate = AddCompositeIndexes(existingProperties.IndexingPolicy, definition.CompositeIndexes);
            if (definition.EnableTimeToLive && existingProperties.DefaultTimeToLive != -1)
            {
                existingProperties.DefaultTimeToLive = -1;
                needsUpdate = true;
            }

            if (needsUpdate)
            {
                await response.Container.ReplaceContainerAsync(existingProperties, cancellationToken: cancellationToken);
                containersUpdated++;
            }
        }

        _logger.LogInformation(
            "Cosmos schema initialization completed. Database: {DatabaseName}; DatabaseCreated: {DatabaseCreated}; ContainersCreated: {ContainersCreated}; ContainersUpdated: {ContainersUpdated}",
            _databaseName,
            databaseCreated,
            containersCreated,
            containersUpdated);
    }

    private static bool AddCompositeIndexes(
        IndexingPolicy indexingPolicy,
        IReadOnlyList<IReadOnlyList<string>>? definitions)
    {
        if (definitions is null)
            return false;

        var changed = false;
        foreach (var definition in definitions)
        {
            var exists = indexingPolicy.CompositeIndexes.Any(index =>
                index.Select(path => path.Path).SequenceEqual(definition, StringComparer.OrdinalIgnoreCase));
            if (exists)
                continue;

            indexingPolicy.CompositeIndexes.Add(new System.Collections.ObjectModel.Collection<CompositePath>(
                definition.Select(path => new CompositePath
                {
                    Path = path,
                    Order = CompositePathSortOrder.Ascending
                }).ToList()));
            changed = true;
        }

        return changed;
    }

    private sealed record ContainerDefinition(
        string Name,
        string PartitionKeyPath,
        IReadOnlyList<IReadOnlyList<string>>? CompositeIndexes = null,
        bool EnableTimeToLive = false);
}
