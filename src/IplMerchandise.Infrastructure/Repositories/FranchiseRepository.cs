using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Newtonsoft.Json;

namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>
/// Provides Cosmos DB persistence operations for IPL franchises.
/// </summary>
public sealed class FranchiseRepository : IFranchiseRepository
{
    private readonly Container _container;

    public FranchiseRepository(
        CosmosClient cosmosClient,
        string databaseName)
    {
        ArgumentNullException.ThrowIfNull(cosmosClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        _container = cosmosClient.GetContainer(
            databaseName,
            "Franchises");
    }

    /// <inheritdoc/>
    public async Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var query = _container
            .GetItemLinqQueryable<FranchiseDocument>()
            .Where(franchise => franchise.Code == code)
            .Select(franchise => franchise.Id)
            .Take(1);

        using var iterator = query.ToFeedIterator();

        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync(cancellationToken);

            if (response.Count > 0)
                return true;
        }

        return false;
    }

    /// <inheritdoc/>
    public async Task<Franchise?> GetByIdAsync(
        string franchiseId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);

        try
        {
            var response = await _container.ReadItemAsync<FranchiseDocument>(
                franchiseId,
                new PartitionKey(franchiseId),
                cancellationToken: cancellationToken);
            var document = response.Resource;

            return new Franchise(
                document.Id,
                document.Name,
                document.Code,
                document.Description,
                document.LogoUrl,
                document.IsActive);
        }
        catch (CosmosException exception)
            when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public async Task AddAsync(
        Franchise franchise,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(franchise);

        var document = new FranchiseDocument
        {
            Id = franchise.Id,
            Name = franchise.Name,
            Code = franchise.Code,
            Description = franchise.Description,
            LogoUrl = franchise.LogoUrl,
            IsActive = franchise.IsActive
        };

        await _container.CreateItemAsync(
            document,
            new PartitionKey(document.Id),
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Franchise>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default)
    {
        var query = _container
        .GetItemLinqQueryable<FranchiseDocument>()
        .Where(franchise => !activeOnly || franchise.IsActive)
        .OrderBy(franchise => franchise.Name)
        .ToFeedIterator();

        var franchises = new List<Franchise>();

        using (query)
        {
            while (query.HasMoreResults)
            {
                var response = await query.ReadNextAsync(cancellationToken);

                franchises.AddRange(response.Select(document =>
                    new Franchise(
                        document.Id,
                        document.Name,
                        document.Code,
                        document.Description,
                        document.LogoUrl,
                        document.IsActive)));
            }
        }

        return franchises;
    }

    private sealed class FranchiseDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("code")]
        public string Code { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("logoUrl")]
        public string? LogoUrl { get; set; }

        [JsonProperty("isActive")]
        public bool IsActive { get; set; }
    }
}
