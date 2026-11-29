using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Linq;
using Newtonsoft.Json;

namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>Provides durable Cosmos persistence for idempotency records.</summary>
public sealed class IdempotencyRepository : IIdempotencyRepository
{
    private readonly Container _container;

    /// <summary>Initializes the idempotency repository.</summary>
    public IdempotencyRepository(CosmosClient client, string databaseName)
    {
        _container = client.GetDatabase(databaseName).GetContainer("IdempotencyRecords");
    }

    /// <inheritdoc />
    public async Task<bool> CreateAsync(IdempotencyRecord record, CancellationToken cancellationToken = default)
    {
        try
        {
            await _container.CreateItemAsync(ToDocument(record), new PartitionKey(record.CustomerId), cancellationToken: cancellationToken);
            return true;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Conflict) { return false; }
    }

    /// <inheritdoc />
    public async Task<IdempotencyRecord?> GetAsync(string customerId, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        var id = CreateDocumentId(customerId, idempotencyKey);
        try
        {
            var response = await _container.ReadItemAsync<IdempotencyDocument>(id, new PartitionKey(customerId), cancellationToken: cancellationToken);
            return Restore(response.Resource);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound) { return null; }
    }

    /// <inheritdoc />
    public async Task SaveAsync(IdempotencyRecord record, CancellationToken cancellationToken = default)
    {
        await _container.ReplaceItemAsync(ToDocument(record), ToDocumentId(record), new PartitionKey(record.CustomerId), cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<IdempotencyRecord>> GetFailedAsync(CancellationToken cancellationToken = default)
    {
        var query = _container.GetItemLinqQueryable<IdempotencyDocument>()
            .Where(record => record.Status == IdempotencyStatus.Failed)
            .ToFeedIterator();
        var result = new List<IdempotencyRecord>();
        while (query.HasMoreResults)
        {
            var page = await query.ReadNextAsync(cancellationToken);
            result.AddRange(page.Select(Restore));
        }
        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<IdempotencyRecord>> GetIncompleteAsync(CancellationToken cancellationToken = default)
    {
        var recoveryCutoffUtc = DateTime.UtcNow.AddMinutes(-2);
        var query = _container.GetItemLinqQueryable<IdempotencyDocument>()
            .Where(record => record.Status == IdempotencyStatus.Failed ||
                (record.Status == IdempotencyStatus.Processing && record.CreatedAtUtc <= recoveryCutoffUtc))
            .ToFeedIterator();
        var result = new List<IdempotencyRecord>();
        while (query.HasMoreResults)
        {
            var page = await query.ReadNextAsync(cancellationToken);
            result.AddRange(page.Select(Restore));
        }
        return result;
    }

    private static string CreateDocumentId(string customerId, string key) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(customerId + "|" + key))).ToLowerInvariant();
    private static string ToDocumentId(IdempotencyRecord record) => CreateDocumentId(record.CustomerId, record.IdempotencyKey);
    private static IdempotencyDocument ToDocument(IdempotencyRecord record) => new()
    {
        Id = ToDocumentId(record),
        CustomerId = record.CustomerId,
        IdempotencyKey = record.IdempotencyKey,
        RequestFingerprint = record.RequestFingerprint,
        Status = record.Status,
        ResourceId = record.ResourceId,
        CreatedAtUtc = record.CreatedAtUtc,
        ExpiresAtUtc = record.ExpiresAtUtc
    };
    private static IdempotencyRecord Restore(IdempotencyDocument document) => IdempotencyRecord.Restore(document.Id, document.CustomerId, document.IdempotencyKey, document.RequestFingerprint, document.Status, document.ResourceId, document.CreatedAtUtc, document.ExpiresAtUtc);

    private sealed class IdempotencyDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;
        [JsonProperty("customerId")]
        public string CustomerId { get; set; } = string.Empty;
        [JsonProperty("idempotencyKey")]
        public string IdempotencyKey { get; set; } = string.Empty;
        [JsonProperty("requestFingerprint")]
        public string RequestFingerprint { get; set; } = string.Empty;
        [JsonProperty("status")]
        public IdempotencyStatus Status { get; set; }
        [JsonProperty("resourceId")]
        public string? ResourceId { get; set; }
        [JsonProperty("createdAtUtc")]
        public DateTime CreatedAtUtc { get; set; }
        [JsonProperty("expiresAtUtc")]
        public DateTime ExpiresAtUtc { get; set; }
    }
}
