using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.ValueObjects;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Newtonsoft.Json;

namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>Provides Cosmos persistence for flat shipping rates.</summary>
public sealed class ShippingRateRepository : IShippingRateRepository
{
    private readonly Container _container;

    /// <summary>Initializes the shipping rate repository.</summary>
    public ShippingRateRepository(CosmosClient client, string databaseName)
    {
        _container = client.GetDatabase(databaseName).GetContainer("ShippingRates");
    }

    /// <inheritdoc />
    public async Task AddAsync(ShippingRate rate, CancellationToken cancellationToken = default)
    {
        await _container.CreateItemAsync(ToDocument(rate), new PartitionKey(rate.StateCode), cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task SaveAsync(ShippingRate rate, CancellationToken cancellationToken = default)
    {
        await _container.UpsertItemAsync(ToDocument(rate), new PartitionKey(rate.StateCode), cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ShippingRate?> GetByStateCodeAsync(string stateCode, CancellationToken cancellationToken = default)
    {
        var code = IndianStateCode.Normalize(stateCode);
        try
        {
            var response = await _container.ReadItemAsync<ShippingRateDocument>(code, new PartitionKey(code), cancellationToken: cancellationToken);
            return ToDomain(response.Resource);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            var existingAliases = await GetAllAsync(cancellationToken: cancellationToken);
            return existingAliases.FirstOrDefault(rate => rate.StateCode == code);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ShippingRate>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default)
    {
        var query = _container.GetItemLinqQueryable<ShippingRateDocument>()
            .Where(rate => !activeOnly || rate.IsActive)
            .OrderBy(rate => rate.StateCode)
            .ToFeedIterator();
        var result = new List<ShippingRate>();
        while (query.HasMoreResults)
        {
            var page = await query.ReadNextAsync(cancellationToken);
            result.AddRange(page.Select(ToDomain));
        }

        return result
            .GroupBy(rate => rate.StateCode, StringComparer.OrdinalIgnoreCase)
            .Select(group => group
                .OrderByDescending(rate => rate.IsActive)
                .ThenBy(rate => rate.Id.Equals(rate.StateCode, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .First())
            .ToArray();
    }

    private static ShippingRateDocument ToDocument(ShippingRate rate) => new()
    {
        Id = rate.StateCode,
        StateCode = rate.StateCode,
        StateName = rate.StateName,
        ShippingCharge = rate.ShippingCharge,
        IsActive = rate.IsActive,
        CreatedAtUtc = rate.CreatedAtUtc,
        UpdatedAtUtc = rate.UpdatedAtUtc
    };

    private static ShippingRate ToDomain(ShippingRateDocument document) => ShippingRate.Restore(document.Id, document.StateCode, document.StateName, document.ShippingCharge, document.IsActive, document.CreatedAtUtc, document.UpdatedAtUtc);

    private sealed class ShippingRateDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;
        [JsonProperty("stateCode")]
        public string StateCode { get; set; } = string.Empty;
        [JsonProperty("stateName")]
        public string? StateName { get; set; }
        [JsonProperty("shippingCharge")]
        public decimal ShippingCharge { get; set; }
        [JsonProperty("isActive")]
        public bool IsActive { get; set; }
        [JsonProperty("createdAtUtc")]
        public DateTime CreatedAtUtc { get; set; }
        [JsonProperty("updatedAtUtc")]
        public DateTime UpdatedAtUtc { get; set; }
    }
}
